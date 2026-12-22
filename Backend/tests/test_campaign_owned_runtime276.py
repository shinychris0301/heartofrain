"""Owned schema126 launcher on a disposable staging authority, no VPS mutation."""

import asyncio
from contextlib import closing
import json
from pathlib import Path
import shutil
import sqlite3
import tempfile
import threading
import time
import unittest
from unittest.mock import patch
import uuid
import warnings

import httpx

from hotr_backend import campaign_owned_runtime276 as owned
from hotr_backend import staging105 as staging
from hotr_backend import staging_sdk126 as sdk
from hotr_backend.campaign_history_migration271 import rehearse_sdk125_history
from hotr_backend.wallet_schemas import ReserveAttempt, WalletCommand
from tests.test_campaign_versioned_replay273 import ScriptedVersionWorker, NEW_APPROVAL, NEW_PINS
from tests.test_campaign_history_migration271 import APPROVAL, PINS, PINSET
from starlette.exceptions import StarletteDeprecationWarning
with warnings.catch_warnings():
    warnings.simplefilter('ignore', StarletteDeprecationWarning)
    from tests.test_staging_sdk126 import Fixture


ROOT = Path(__file__).resolve().parents[2]
DRAFT = ROOT / 'Verification/Campaign/Current269/ServerLevelCatalog.DRAFT.json'


class CampaignOwnedRuntime276Tests(unittest.TestCase):
    @staticmethod
    async def _ready_status(app):
        async with httpx.AsyncClient(transport=httpx.ASGITransport(app=app),
                                     base_url='http://owned.local') as client:
            return (await client.get('/readyz')).status_code

    def setUp(self):
        # Staging rejects private data inside the source tree.
        scratch = Path(ROOT.anchor) / 'HOTR_Review276Temp'
        scratch.mkdir(parents=True, exist_ok=True)
        with patch.object(tempfile, 'tempdir', str(scratch)):
            self.f = Fixture()
        self.addCleanup(self.f.close)
        self.f.prepare()
        self.f.document['replay'] = dict(enabled=True,
            bundle=str(self.f.root / 'old-worker'),
            approvalFile=str(self.f.root / 'old-approval.json'),
            approvalSHA256=APPROVAL)
        self.f.manifest_path.write_text(json.dumps(self.f.document))
        self.f.m = staging.read_manifest(self.f.manifest_path)
        self.old = ScriptedVersionWorker(APPROVAL, PINSET, PINS)
        draft = json.loads(DRAFT.read_text('utf-8'))
        self.new = ScriptedVersionWorker(NEW_APPROVAL,
            {'levels': [{'level': row['level'], 'sha256': row['configHash'], 'moves': row['moves']}
                        for row in draft['levels']]}, NEW_PINS)
        self.catalog_file = self.f.root / 'draft.json'
        self.catalog_file.write_bytes(DRAFT.read_bytes())
        self.config_file = self.f.m.data_directory / owned.CONFIG
        self.config = dict(version=1, catalogFile=str(self.catalog_file),
            catalogSHA256=owned._digest(self.catalog_file), oldApprovalSHA256=APPROVAL,
            newBundle=str(self.f.root / 'new-worker'),
            newApprovalFile=str(self.f.root / 'new-approval.json'),
            newApprovalSHA256=NEW_APPROVAL)
        self.config_file.write_text(json.dumps(self.config))
        self.patches = [patch.object(staging, '_configuration_and_worker', return_value=self.old),
                        patch.object(owned, 'ApprovedWorker', return_value=self.new)]
        for item in self.patches:
            item.start()
            self.addCleanup(item.stop)

    def migrate(self):
        with closing(sqlite3.connect(self.f.path)) as source, closing(sqlite3.connect(':memory:')) as memory:
            source.backup(memory)
            rehearse_sdk125_history(memory, APPROVAL, PINS, PINSET)
            with closing(sqlite3.connect(self.f.path)) as destination:
                memory.backup(destination)

    def test_sdk125_and_bad_catalog_fail_before_socket_or_mutation(self):
        before = self.f.path.read_bytes()
        with self.assertRaises(Exception):
            owned.preflight(self.f.m)
        self.assertEqual(self.f.path.read_bytes(), before)
        self.migrate()
        self.config['catalogSHA256'] = '0' * 64
        self.config_file.write_text(json.dumps(self.config))
        with self.assertRaises(Exception):
            owned.preflight(self.f.m)
        self.assertFalse(any(self.f.m.data_directory.glob('rendezvous-*')))

    def test_configuration_cannot_relabel_old_bundle_as_new(self):
        self.migrate()
        self.config['newBundle'] = self.f.m.replay.bundle
        self.config_file.write_text(json.dumps(self.config))
        with self.assertRaisesRegex(staging.StagingError,
                                    'campaign276_distinct_workers_required'):
            owned.preflight(self.f.m)

    def test_owned_launch_restart_and_old_new_saved_routes(self):
        actor = self.f.app.state.authority.authenticate(self.f.identity['token'])
        wallet = self.f.app.state.wallet
        view = wallet.view(actor)
        old = wallet.reserve(actor, ReserveAttempt(commandId=uuid.uuid4().hex,
            expectedRevision=view['revision'], level=1, starting=[0, 0, 0, 0]))
        old_id = old['attempt']['attemptId']
        wallet.command(actor, old_id, 'start', WalletCommand(
            commandId=uuid.uuid4().hex, expectedRevision=old['wallet']['revision']))
        self.migrate()
        self.assertEqual(owned.preflight(self.f.m)['schemaVersion'], 126)

        async def run(app):
            async with httpx.AsyncClient(transport=httpx.ASGITransport(app=app),
                                         base_url='http://owned.local') as client:
                headers = self.f.headers
                old_verify = await client.post(f'/v1/gameplay/attempts/{old_id}/verify',
                    headers=headers, json={'commandId': uuid.uuid4().hex,
                                           'expectedPrefixRevision': 0, 'actions': []})
                self.assertEqual(old_verify.status_code, 200, old_verify.text)
                fresh = app.state.authority.provision()
                new_headers = {'Authorization': 'Bearer ' + fresh['token']}
                current = await client.get('/v1/wallet', headers=new_headers)
                reservation = await client.post('/v1/attempts/reserve', headers=new_headers,
                    json={'commandId': uuid.uuid4().hex,
                          'expectedRevision': current.json()['revision'],
                          'level': 1, 'starting': [0, 0, 0, 0]})
                self.assertEqual(reservation.status_code, 200, reservation.text)
                new_id = reservation.json()['attempt']['attemptId']
                started = await client.post(f'/v1/attempts/{new_id}/start', headers=new_headers,
                    json={'commandId': uuid.uuid4().hex,
                          'expectedRevision': reservation.json()['wallet']['revision']})
                self.assertEqual(started.status_code, 200, started.text)
                new_verify = await client.post(f'/v1/gameplay/attempts/{new_id}/verify',
                    headers=new_headers, json={'commandId': uuid.uuid4().hex,
                                               'expectedPrefixRevision': 0, 'actions': []})
                self.assertEqual(new_verify.status_code, 200, new_verify.text)
                self.assertEqual(new_verify.json()['state'], 'Committed')
                return new_id, fresh['token']

        with owned.application_context(self.f.m) as app:
            self.assertEqual(app.state.authority.database.campaign_versioned126, True)
            self.assertEqual(asyncio.run(self._ready_status(app)), 200)
            new_id, token = asyncio.run(run(app))
            self.assertEqual(len(self.old.calls), 1)
            self.assertEqual(len(self.new.calls), 1)
        with owned.application_context(self.f.m) as reopened:
            self.assertEqual(asyncio.run(self._ready_status(reopened)), 200)
            authority = reopened.state.authority
            old_actor = authority.authenticate(self.f.identity['token'])
            new_actor = authority.authenticate(token)
            self.assertIs(reopened.state.replay_broker._for(old_actor, old_id).worker, self.old)
            self.assertIs(reopened.state.replay_broker._for(new_actor, new_id).worker, self.new)
            self.assertTrue(reopened.state.replay_broker._for(new_actor, new_id).dispatcher)
        with closing(sqlite3.connect(self.f.path)) as db:
            self.assertEqual(db.execute('SELECT COUNT(*) FROM campaign_attempt_version126 '
                                        'WHERE provenance="new_reservation"').fetchone()[0], 1)

    def test_legacy_client_reserves_old_board_and_versioned_client_opts_in(self):
        self.config['legacyReserveDefault'] = True
        self.config_file.write_text(json.dumps(self.config))
        self.migrate()

        async def reserve(app, versioned):
            async with httpx.AsyncClient(transport=httpx.ASGITransport(app=app),
                                         base_url='http://owned.local') as client:
                identity = app.state.authority.provision()
                headers = {'Authorization': 'Bearer ' + identity['token']}
                wallet = (await client.get('/v1/wallet', headers=headers)).json()
                body = {'commandId': uuid.uuid4().hex,
                        'expectedRevision': wallet['revision'], 'level': 1,
                        'starting': [0, 0, 0, 0]}
                path = '/v1/attempts/reserve'
                if versioned:
                    body['configHash'] = self.new.pins['levels'][0]['sha256']
                    path += '-versioned'
                reply = await client.post(path, headers=headers, json=body)
                self.assertEqual(reply.status_code, 200, reply.text)
                attempt = reply.json()['attempt']
                expected = (self.new.pins if versioned else PINSET)['levels'][0]['sha256']
                self.assertEqual(attempt['configHash'], expected)
                actor = app.state.authority.authenticate(identity['token'])
                worker = app.state.replay_broker._for(actor, attempt['attemptId']).worker
                self.assertIs(worker, self.new if versioned else self.old)
                again = await client.post(path, headers=headers, json=body)
                self.assertEqual(again.status_code, 200)
                self.assertEqual(again.json()['attempt']['attemptId'], attempt['attemptId'])
                started = await client.post('/v1/attempts/' + attempt['attemptId'] + '/start',
                    headers=headers, json={'commandId': uuid.uuid4().hex,
                                           'expectedRevision': reply.json()['wallet']['revision']})
                self.assertEqual(started.status_code, 200, started.text)
                verified = await client.post('/v1/gameplay/attempts/' + attempt['attemptId'] + '/verify',
                    headers=headers, json={'commandId': uuid.uuid4().hex,
                                           'expectedPrefixRevision': 0, 'actions': []})
                self.assertEqual((verified.status_code, verified.json()['state']),
                                 (200, 'Committed'))
                return identity, attempt

        with owned.application_context(self.f.m) as app:
            legacy_identity, legacy = asyncio.run(reserve(app, False))
            new_identity, new = asyncio.run(reserve(app, True))
            async def reject_old_hash_on_new_endpoint():
                async with httpx.AsyncClient(transport=httpx.ASGITransport(app=app),
                                             base_url='http://owned.local') as client:
                    identity = app.state.authority.provision()
                    headers = {'Authorization': 'Bearer ' + identity['token']}
                    wallet = (await client.get('/v1/wallet', headers=headers)).json()
                    reply = await client.post('/v1/attempts/reserve-versioned', headers=headers,
                        json={'commandId': uuid.uuid4().hex, 'expectedRevision': wallet['revision'],
                              'level': 1, 'starting': [0, 0, 0, 0],
                              'configHash': PINSET['levels'][0]['sha256']})
                    self.assertEqual((reply.status_code, reply.json()['error']),
                                     (409, 'level_version_not_active'))
            asyncio.run(reject_old_hash_on_new_endpoint())
        with owned.application_context(self.f.m) as reopened:
            for identity, attempt, worker in ((legacy_identity, legacy, self.old),
                                              (new_identity, new, self.new)):
                actor = reopened.state.authority.authenticate(identity['token'])
                self.assertIs(reopened.state.replay_broker._for(actor,
                              attempt['attemptId']).worker, worker)

    def test_missing_old_worker_and_changed_configuration_fail_closed(self):
        self.migrate()
        with self.assertRaises(Exception):
            with sdk.application_context(self.f.m):
                self.fail('The old SDK125 launcher must reject schema126')
        with patch.object(staging, '_configuration_and_worker', return_value=None):
            with self.assertRaises(Exception):
                owned.preflight(self.f.m)
        with owned.application_context(self.f.m) as app:
            with self.assertRaises(staging.StagingError):
                with owned.application_context(self.f.m):
                    self.fail('A second launcher cannot own this authority')
            self.config_file.write_text(self.config_file.read_text() + ' ')
            with self.assertRaises(Exception):
                app.state.campaign_permit276.validate(self.f.path)
            app.state.campaign_permit276._checked_at = 0
            self.assertFalse(app.state.campaign_permit276.enter())

    def test_shutdown_waits_for_background_dispatcher_before_unlock(self):
        self.migrate()
        with owned.application_context(self.f.m) as app:
            broker = next(iter(app.state.replay_broker._brokers.values()))
            with broker._queue_lock:
                broker._draining = True
            def finish():
                with broker._queue_lock:
                    broker._draining = False
            timer = threading.Timer(.15, finish)
            timer.start()
            self.addCleanup(timer.join)
            began = time.monotonic()
            app.state.replay_broker.stop_dispatcher()
            self.assertGreaterEqual(time.monotonic() - began, .12)

    def test_actual_old_and_new_unity_workers_on_owned_copy_when_present(self):
        old_root = ROOT / '.verification-cache/PinnedReplay83'
        new_root = ROOT / '.verification-cache/Review272'
        old_approval = old_root / 'ProofRuns/27891d602a644d7b9afb15cf6af28074/Local_Approval.json'
        new_approval = new_root / 'Local_Approval.json'
        if not all(path.is_file() for path in (old_approval, new_approval,
                old_root / 'Worker/PinnedReplayWorker.exe',
                new_root / 'Worker/PinnedReplayWorker.exe')):
            self.skipTest('Local approved Unity worker artifacts are absent')
        from hotr_backend.replay_contract import ApprovedWorker
        for item in self.patches:
            item.stop()
        old = ApprovedWorker(old_root / 'Worker', old_approval,
                             owned._digest(old_approval), self.f.m.data_directory / 'replay-jobs',
                             enabled=True)
        new = ApprovedWorker(new_root / 'Worker', new_approval,
                             owned._digest(new_approval), self.f.m.data_directory / 'replay-jobs',
                             enabled=True)
        _, old_pins, old_pin_sha = old._verify_bundle()
        new._verify_bundle()
        self.f.document['replay'] = dict(enabled=True, bundle=str(old_root / 'Worker'),
            approvalFile=str(old_approval), approvalSHA256=old.approval_sha256)
        self.f.manifest_path.write_text(json.dumps(self.f.document))
        self.f.m = staging.read_manifest(self.f.manifest_path)
        self.config.update(oldApprovalSHA256=old.approval_sha256,
            newBundle=str(new_root / 'Worker'), newApprovalFile=str(new_approval),
            newApprovalSHA256=new.approval_sha256)
        self.config_file.write_text(json.dumps(self.config))
        config_root = self.f.root / 'old-config'
        shutil.copytree(ROOT / 'Backend/config', config_root)
        old_catalog_file = config_root / 'levels.json'
        old_catalog = json.loads(old_catalog_file.read_text('utf-8'))
        old_level17 = old_pins['levels'][16]
        old_catalog['levels'][16].update(sourceSHA256=old_level17['sha256'],
                                         configHash=old_level17['sha256'],
                                         moves=old_level17['moves'])
        old_catalog_file.write_text(json.dumps(old_catalog))
        actor = self.f.app.state.authority.authenticate(self.f.identity['token'])
        wallet = self.f.app.state.wallet
        view = wallet.view(actor)
        old_attempt = wallet.reserve(actor, ReserveAttempt(commandId=uuid.uuid4().hex,
            expectedRevision=view['revision'], level=1, starting=[0, 0, 0, 0]))
        old_id = old_attempt['attempt']['attemptId']
        wallet.command(actor, old_id, 'start', WalletCommand(commandId=uuid.uuid4().hex,
            expectedRevision=old_attempt['wallet']['revision']))
        with closing(sqlite3.connect(self.f.path)) as source, closing(sqlite3.connect(':memory:')) as memory:
            source.backup(memory)
            rehearse_sdk125_history(memory, old.approval_sha256, old_pin_sha, old_pins)
            with closing(sqlite3.connect(self.f.path)) as destination:
                memory.backup(destination)
        with patch.object(staging, 'CONFIG', config_root):
            with owned.application_context(self.f.m) as app:
                async def play():
                    async with httpx.AsyncClient(transport=httpx.ASGITransport(app=app),
                                                 base_url='http://owned.local') as client:
                        old_headers = self.f.headers
                        old_result = await client.post(f'/v1/gameplay/attempts/{old_id}/verify',
                            headers=old_headers, json={'commandId': uuid.uuid4().hex,
                                                       'expectedPrefixRevision': 0, 'actions': []})
                        self.assertEqual(old_result.status_code, 200, old_result.text)
                        fresh = app.state.authority.provision()
                        headers = {'Authorization': 'Bearer ' + fresh['token']}
                        wallet_view = await client.get('/v1/wallet', headers=headers)
                        reservation = await client.post('/v1/attempts/reserve', headers=headers,
                            json={'commandId': uuid.uuid4().hex,
                                  'expectedRevision': wallet_view.json()['revision'],
                                  'level': 1, 'starting': [0, 0, 0, 0]})
                        self.assertEqual(reservation.status_code, 200, reservation.text)
                        attempt = reservation.json()['attempt']['attemptId']
                        started = await client.post(f'/v1/attempts/{attempt}/start', headers=headers,
                            json={'commandId': uuid.uuid4().hex,
                                  'expectedRevision': reservation.json()['wallet']['revision']})
                        self.assertEqual(started.status_code, 200, started.text)
                        result = await client.post(f'/v1/gameplay/attempts/{attempt}/verify',
                            headers=headers, json={'commandId': uuid.uuid4().hex,
                                                   'expectedPrefixRevision': 0, 'actions': []})
                        self.assertEqual(result.status_code, 200, result.text)
                        self.assertEqual(result.json()['state'], 'Committed')
                asyncio.run(play())


if __name__ == '__main__':
    unittest.main()
