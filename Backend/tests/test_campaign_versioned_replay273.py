"""SDK126 owned-copy routing: old attempts stay old, new reservations use new."""

from contextlib import closing
import asyncio
import json
from pathlib import Path
import sqlite3
import unittest
import uuid

from hotr_backend.campaign_history_migration271 import (HistoryMigrationError,
    rehearse_sdk125_history, rollback_memory_rehearsal)
from hotr_backend.campaign_versioned_replay273 import CampaignBoundAttempts273, CampaignVersionedReplay273
from hotr_backend.campaign_copy_runtime273 import open_isolated_campaign_application
from hotr_backend.operations import OperationError
from hotr_backend.replay_contract import ApprovedWorker, ReplayError, encode_job, sha256
from hotr_backend.replay_schemas import ReplayTool, VerifyReplay
from hotr_backend.replay_versions117 import WorkerRegistry
from hotr_backend.service import Authority, ServiceError
from hotr_backend.storage import Database
from hotr_backend.wallet import Wallet
from hotr_backend.wallet_schemas import LevelCatalog, ReserveAttempt, WalletCommand
from tests import test_campaign_history_migration271 as migration_fixture


ROOT = Path(__file__).resolve().parents[2]
CONFIG = ROOT / 'Backend/config'
DRAFT = ROOT / 'Verification/Campaign/Current269/ServerLevelCatalog.DRAFT.json'
APPROVAL, PINS, PINSET = (migration_fixture.APPROVAL, migration_fixture.PINS,
                          migration_fixture.PINSET)
NEW_APPROVAL = 'd' * 64
NEW_PINS = 'c' * 64


def ident():
    return uuid.uuid4().hex


class ScriptedVersionWorker(ApprovedWorker):
    """Test-only worker protocol; no Unity executable or payment assertion."""
    def __init__(self, approval, pins, pins_hash):
        self.approval_sha256, self.pins, self.digest = approval, pins, pins_hash
        self.enabled, self.timeout, self.calls = True, 60, []
        self.proof_override = None

    def _verify_bundle(self):
        return {}, self.pins, self.digest

    def run(self, job):
        self.calls.append(job)
        moves, turn, rows = job['initialMoves'], 0, []
        for action in job['actions']:
            if action['kind'] in ('Swap', 'Tap'):
                moves -= 1
                turn += 1
            elif action['kind'] == 'Continue':
                moves = 5
            rows.append({'index': action['index'], 'kind': action['kind'],
                         'moves': moves, 'turn': turn, 'status': 'Playing',
                         'checkpointSHA256': sha256(str(action['index']).encode())})
        result = {'version': 1, 'status': 'PASS_PINNED_MODEL_REPLAY', 'code': '',
                  'unity': '2022.3.62f3', 'jobSHA256': sha256(encode_job(job)),
                  'pinsSHA256': job['pinsSHA256'], 'levelSHA256': job['levelSHA256'],
                  'checkpointSHA256': rows[-1]['checkpointSHA256'] if rows else sha256(b'scripted-opening'),
                  'outcome': 'Playing', 'level': job['level'], 'actions': len(rows),
                  'moves': moves, 'turn': turn, 'remainingGoals': 20,
                  'productionEnabled': False, 'financialMutation': False, 'actionResults': rows}
        return {'result': result, 'approvalSHA256': self.proof_override or self.approval_sha256}


class CampaignVersionedReplay273Tests(unittest.TestCase):
    def setUp(self):
        self.fixture = migration_fixture.Migration271Tests()
        self.fixture.setUp()
        self.addCleanup(self.fixture.folder.cleanup)
        self.now = 100 * 86400
        source_database = Database(self.fixture.path, _sdk_commerce125=True)
        source_authority = Authority(source_database, CONFIG, lambda: self.now)
        source_wallet = Wallet(source_authority, CONFIG)
        self.old_identity = source_authority.provision()
        actor = source_authority.authenticate(self.old_identity['token'])
        balance = source_wallet.view(actor)
        reserved = source_wallet.reserve(actor, ReserveAttempt(
            commandId=ident(), expectedRevision=balance['revision'], level=1, starting=[0, 0, 0, 0]))
        self.old_attempt = reserved['attempt']['attemptId']
        source_wallet.command(actor, self.old_attempt, 'start', WalletCommand(
            commandId=ident(), expectedRevision=reserved['wallet']['revision']))
        self.closed_identity = source_authority.provision()
        closed_actor = source_authority.authenticate(self.closed_identity['token'])
        closed_balance = source_wallet.view(closed_actor)
        closed_reservation = source_wallet.reserve(closed_actor, ReserveAttempt(
            commandId=ident(), expectedRevision=closed_balance['revision'], level=1,
            starting=[0, 0, 0, 0]))
        self.closed_attempt = closed_reservation['attempt']['attemptId']
        closed_start = source_wallet.command(closed_actor, self.closed_attempt, 'start', WalletCommand(
            commandId=ident(), expectedRevision=closed_reservation['wallet']['revision']))
        source_wallet.command(closed_actor, self.closed_attempt, 'quit', WalletCommand(
            commandId=ident(), expectedRevision=closed_start['wallet']['revision']))

        path = self.fixture.path.parent / 'campaign126.sqlite3'
        with closing(sqlite3.connect(self.fixture.path)) as source, closing(sqlite3.connect(':memory:')) as memory:
            source.backup(memory)
            rehearse_sdk125_history(memory, APPROVAL, PINS, PINSET)
            with closing(sqlite3.connect(path)) as destination:
                memory.backup(destination)
        self.database = Database(path, _sdk_commerce125=True, _campaign_versioned126=True)
        self.authority = Authority(self.database, CONFIG, lambda: self.now)
        self.wallet = Wallet(self.authority, CONFIG)
        self.wallet.catalog = LevelCatalog.model_validate_json(DRAFT.read_bytes())
        self.old = ScriptedVersionWorker(APPROVAL, PINSET, PINS)
        self.new = ScriptedVersionWorker(NEW_APPROVAL,
            {'levels': [{'level': row.level, 'sha256': row.configHash, 'moves': row.moves}
                        for row in self.wallet.catalog.levels]}, NEW_PINS)
        self.registry = WorkerRegistry([self.old, self.new], NEW_APPROVAL)
        self.bound = CampaignBoundAttempts273(self.wallet, self.registry)
        self.replay = CampaignVersionedReplay273(self.bound)
        self.old_actor = self.authority.authenticate(self.old_identity['token'])
        self.new_identity = self.authority.provision()
        self.new_actor = self.authority.authenticate(self.new_identity['token'])

    def reserve_new(self):
        balance = self.wallet.view(self.new_actor)
        request = ReserveAttempt(commandId=ident(), expectedRevision=balance['revision'],
                                 level=1, starting=[0, 0, 0, 0])
        return request, self.bound.reserve(self.new_actor, request)

    def verify(self, actor, attempt, replay=None):
        request = VerifyReplay(commandId=ident(), expectedPrefixRevision=0, actions=[])
        return (replay or self.replay).submit(actor, attempt, 'Verify', request)

    def test_old_and_new_replay_with_immutable_saved_bindings(self):
        old_binding, old_worker = self.bound.worker_for_attempt(self.old_actor, self.old_attempt)
        self.assertIs(old_worker, self.old)
        self.assertEqual(old_binding.approval_sha256, APPROVAL)
        self.assertEqual(self.verify(self.old_actor, self.old_attempt)['state'], 'Committed')
        request, reserved = self.reserve_new()
        self.assertEqual(self.bound.reserve(self.new_actor, request), reserved)
        new_attempt = reserved['attempt']['attemptId']
        self.bound.start(self.new_actor, new_attempt, WalletCommand(
            commandId=ident(), expectedRevision=reserved['wallet']['revision']))
        self.assertEqual(self.verify(self.new_actor, new_attempt)['state'], 'Committed')
        self.assertEqual((len(self.old.calls), len(self.new.calls)), (1, 1))
        with self.database.connect() as db:
            rows = db.execute('''SELECT attempt_id,provenance,approval_sha256 FROM campaign_attempt_version126
                                 WHERE attempt_id IN (?,?)''', (self.old_attempt, new_attempt)).fetchall()
            self.assertEqual({r['attempt_id']: (r['provenance'], r['approval_sha256']) for r in rows},
                             {self.old_attempt: ('future_legacy_route', APPROVAL),
                              new_attempt: ('new_reservation', NEW_APPROVAL)})
            with self.assertRaises(sqlite3.IntegrityError):
                db.execute('UPDATE campaign_attempt_version126 SET approval_sha256=? WHERE attempt_id=?',
                           (NEW_APPROVAL, self.old_attempt))
        # Recreate both brokers after a process-like restart. Saved bindings,
        # not the active worker setting, still choose the two versions.
        restarted_registry = WorkerRegistry([self.old, self.new], APPROVAL)
        restarted = CampaignVersionedReplay273(CampaignBoundAttempts273(self.wallet, restarted_registry))
        self.assertIs(restarted._for(self.old_actor, self.old_attempt).worker, self.old)
        self.assertIs(restarted._for(self.new_actor, new_attempt).worker, self.new)

    def test_failed_reservation_rolls_back_attempt_and_binding_together(self):
        before = self.database.connect()
        with before as db:
            attempts = db.execute('SELECT COUNT(*) FROM gameplay_attempts').fetchone()[0]
            bindings = db.execute('SELECT COUNT(*) FROM campaign_attempt_version126').fetchone()[0]
        def fail(stage):
            if stage == 'AfterBinding':
                raise RuntimeError('synthetic_before_commit')
        self.bound.checkpoint = fail
        with self.assertRaisesRegex(RuntimeError, 'synthetic_before_commit'):
            self.reserve_new()
        with self.database.connect() as db:
            self.assertEqual(db.execute('SELECT COUNT(*) FROM gameplay_attempts').fetchone()[0], attempts)
            self.assertEqual(db.execute('SELECT COUNT(*) FROM campaign_attempt_version126').fetchone()[0], bindings)

    def test_wrong_new_worker_proof_cannot_debit_paid_tool_and_resumes(self):
        _, reserved = self.reserve_new()
        attempt = reserved['attempt']['attemptId']
        self.bound.start(self.new_actor, attempt, WalletCommand(
            commandId=ident(), expectedRevision=reserved['wallet']['revision']))
        first = self.verify(self.new_actor, attempt)
        self.assertEqual(first['state'], 'Committed')
        before = self.wallet.view(self.new_actor)
        request = ReplayTool(commandId=ident(), expectedPrefixRevision=1, actions=[],
                             expectedWalletRevision=before['revision'], tool=0, x=1, y=1)
        self.new.proof_override = 'f' * 64
        pending = self.replay.submit(self.new_actor, attempt, 'Tool', request)
        self.assertEqual(pending['state'], 'Pending')
        self.assertEqual(self.wallet.view(self.new_actor)['tools'], before['tools'])
        self.new.proof_override = None
        committed = self.replay.resume(self.new_actor, attempt, request.commandId)
        self.assertEqual(committed['state'], 'Committed')
        self.assertEqual(committed['wallet']['tools'][0], before['tools'][0] - 1)
        self.assertEqual(self.replay.resume(self.new_actor, attempt, request.commandId), committed)
        with self.database.connect() as db:
            self.assertEqual(db.execute('SELECT COUNT(*) FROM replay_paid_bindings WHERE attempt_id=?',
                                        (attempt,)).fetchone()[0], 1)

    def test_terminal_no_replay_is_readable_but_cannot_replay(self):
        actor = self.authority.authenticate(self.closed_identity['token'])
        self.assertEqual(self.wallet.attempt(actor, self.closed_attempt)['state'], 'Lost')
        with self.assertRaises(ServiceError) as error:
            self.bound.worker_for_attempt(actor, self.closed_attempt)
        self.assertEqual(error.exception.code, 'terminal_attempt_has_no_replay')

    def test_missing_old_worker_fails_closed_and_sdk125_open_rejects_126(self):
        with self.assertRaises(OperationError):
            Database(self.database.path, _sdk_commerce125=True)
        only_new = CampaignBoundAttempts273(self.wallet, WorkerRegistry([self.new], NEW_APPROVAL))
        with self.assertRaises(ServiceError) as error:
            only_new.worker_for_attempt(self.old_actor, self.old_attempt)
        self.assertEqual(error.exception.code, 'attempt_worker_unavailable')

    def test_rollback_refuses_new_attempt_even_with_supplied_digest(self):
        self.reserve_new()
        with closing(sqlite3.connect(self.database.path)) as source, closing(sqlite3.connect(':memory:')) as memory:
            source.backup(memory)
            with self.assertRaisesRegex(HistoryMigrationError, 'rollback_new_attempts_present'):
                rollback_memory_rehearsal(memory, '0' * 64)
            self.assertEqual(memory.execute('SELECT version FROM schema_info').fetchone()[0], 126)

    def test_copy_preflight_refuses_missing_old_worker_and_unbound_attempt(self):
        commerce = self.database.path.parent / 'disabled-sdk-commerce273.json'
        commerce.write_text(json.dumps({'version': 'isolated-campaign273',
            'verificationMode': 'sdk_client_reported', 'enabled': False,
            'appId': None, 'sandbox': True, 'products': []}), encoding='utf-8')
        only_new = WorkerRegistry([self.new], NEW_APPROVAL)
        with self.assertRaisesRegex(ReplayError, 'attempt_worker_unavailable'):
            with open_isolated_campaign_application(self.database.path, DRAFT, only_new,
                                                     commerce, clock=lambda: self.now):
                self.fail('Missing old worker must not open')
        with self.database.transaction() as db:
            level = self.wallet.catalog.levels[0]
            db.execute('''INSERT INTO gameplay_attempts
                (id,player_id,level,config_hash,seed,selected_json,moves,state,created_at,updated_at)
                VALUES(?,?,1,?,1,'[0,0,0,0]',?,'Reserved',0,0)''',
                (ident(), self.new_actor.player, level.configHash, level.moves))
        with self.assertRaisesRegex(RuntimeError, 'isolated_campaign_attempt_mismatch'):
            with open_isolated_campaign_application(self.database.path, DRAFT, self.registry,
                                                     commerce, clock=lambda: self.now):
                self.fail('Unbound attempt must not open')
        self.assertFalse((self.database.path.parent / '.campaign-copy-runtime273.lock').exists())

    def test_isolated_http_routes_replay_old_and_reserve_new(self):
        import httpx
        commerce = self.database.path.parent / 'disabled-sdk-commerce273.json'
        commerce.write_text(json.dumps({'version': 'isolated-campaign273',
            'verificationMode': 'sdk_client_reported', 'enabled': False,
            'appId': None, 'sandbox': True, 'products': []}), encoding='utf-8')

        async def requests(app):
            async with httpx.AsyncClient(transport=httpx.ASGITransport(app=app),
                                          base_url='http://copy.local') as client:
                old_headers = {'Authorization': 'Bearer ' + self.old_identity['token']}
                new_headers = {'Authorization': 'Bearer ' + self.new_identity['token']}
                old_command = ident()
                old = await client.post(f'/v1/gameplay/attempts/{self.old_attempt}/verify',
                    json={'commandId': old_command, 'expectedPrefixRevision': 0, 'actions': []},
                    headers=old_headers)
                self.assertEqual((old.status_code, old.json()['state']), (200, 'Committed'))
                wallet = await client.get('/v1/wallet', headers=new_headers)
                self.assertEqual(wallet.status_code, 200)
                reserved = await client.post('/v1/attempts/reserve',
                    json={'commandId': ident(), 'expectedRevision': wallet.json()['revision'],
                          'level': 1, 'starting': [0, 0, 0, 0]}, headers=new_headers)
                self.assertEqual(reserved.status_code, 200, reserved.text)
                body = reserved.json()
                attempt = body['attempt']['attemptId']
                started = await client.post(f'/v1/attempts/{attempt}/start',
                    json={'commandId': ident(), 'expectedRevision': body['wallet']['revision']},
                    headers=new_headers)
                self.assertEqual(started.status_code, 200, started.text)
                new_command = ident()
                result = await client.post(f'/v1/gameplay/attempts/{attempt}/verify',
                    json={'commandId': new_command, 'expectedPrefixRevision': 0, 'actions': []},
                    headers=new_headers)
                self.assertEqual((result.status_code, result.json()['state']), (200, 'Committed'))
                self.assertEqual((len(self.old.calls), len(self.new.calls)), (1, 1))
                return attempt, old_command, new_command

        with open_isolated_campaign_application(self.database.path, DRAFT, self.registry,
                                                 commerce, clock=lambda: self.now) as app:
            self.assertTrue((self.database.path.parent / '.campaign-copy-runtime273.lock').is_file())
            new_attempt, old_command, new_command = asyncio.run(requests(app))
            self.assertEqual(app.state.replay_broker._for(self.new_actor, new_attempt).worker,
                             self.new)
        self.assertFalse((self.database.path.parent / '.campaign-copy-runtime273.lock').exists())
        async def after_close():
            async with httpx.AsyncClient(transport=httpx.ASGITransport(app=app),
                                          base_url='http://copy.local') as client:
                return await client.get('/healthz')
        self.assertEqual(asyncio.run(after_close()).status_code, 503)
        with open_isolated_campaign_application(self.database.path, DRAFT, self.registry,
                                                 commerce, clock=lambda: self.now) as restarted:
            async def recovered():
                async with httpx.AsyncClient(transport=httpx.ASGITransport(app=restarted),
                                              base_url='http://copy.local') as client:
                    old = await client.get(
                        f'/v1/gameplay/attempts/{self.old_attempt}/operations/{old_command}',
                        headers={'Authorization': 'Bearer ' + self.old_identity['token']})
                    new = await client.get(
                        f'/v1/gameplay/attempts/{new_attempt}/operations/{new_command}',
                        headers={'Authorization': 'Bearer ' + self.new_identity['token']})
                    return old, new
            old, new = asyncio.run(recovered())
            self.assertEqual((old.status_code, old.json()['state'], new.status_code,
                              new.json()['state']), (200, 'Committed', 200, 'Committed'))
            self.assertEqual((len(self.old.calls), len(self.new.calls)), (1, 1))


if __name__ == '__main__':
    unittest.main()
