"""SDK126 attempt binding and replay adapter.

The owner must migrate a stopped SDK125 authority, validate both approved
workers and pass the active catalog. Ordinary SDK125 startup never enables it.
"""

import hashlib
import json
import time
import uuid

from .replay_contract import ReplayError
from .replay_versions117 import AttemptVersion, WorkerRegistry
from .service import ServiceError
from .staging_versioned_replay117 import _BoundReplayBroker
from .storage import canonical
from .wallet import ZERO
from .wallet_schemas import ReserveAttempt, ReserveAttemptVersioned, WalletCommand


class CampaignBoundAttempts273:
    def __init__(self, wallet, registry, *, legacy_default=False, legacy_approval=None):
        if (type(registry) is not WorkerRegistry
                or not getattr(wallet.database, 'campaign_versioned126', False)
                or type(legacy_default) is not bool
                or (legacy_default and (legacy_approval not in registry._workers
                    or legacy_approval == registry._active))
                or (not legacy_default and legacy_approval is not None)):
            raise ReplayError('campaign_registry_or_sdk_authority_required')
        self.wallet, self.authority, self.registry = wallet, wallet.authority, registry
        self.legacy_default, self.legacy_approval = legacy_default, legacy_approval
        self.checkpoint = None  # local fault injection only

    def _binding(self, db, actor, attempt_id):
        attempt = self.wallet._attempt(db, actor, attempt_id)
        row = db.execute('SELECT * FROM campaign_attempt_version126 WHERE attempt_id=?',
                         (attempt_id,)).fetchone()
        if row is None:
            raise ServiceError(409, 'attempt_version_missing')
        if (row['level'] != attempt['level'] or row['level_sha256'] != attempt['config_hash']
                or attempt['moves'] != row['initial_moves'] + attempt['continues'] * 5):
            raise ServiceError(409, 'attempt_configuration_mismatch')
        if row['provenance'] == 'terminal_no_replay':
            if attempt['state'] not in ('Won', 'Lost', 'Cancelled', 'Released'):
                raise ServiceError(409, 'attempt_configuration_mismatch')
            raise ServiceError(409, 'terminal_attempt_has_no_replay')
        if row['provenance'] not in ('replay_proof', 'future_legacy_route', 'new_reservation'):
            raise ServiceError(409, 'attempt_version_invalid')
        binding = AttemptVersion(row['approval_sha256'], row['pins_sha256'], row['level'],
                                 row['level_sha256'], row['initial_moves'])
        try:
            worker = self.registry.resolve_metadata(binding)
        except ReplayError:
            raise ServiceError(503, 'attempt_worker_unavailable') from None
        return binding, worker

    def reserve(self, actor, request):
        """Commit the new attempt and immutable version in one wallet command."""
        if type(request) is not ReserveAttempt:
            raise ServiceError(422, 'invalid_gameplay_request')
        return self._reserve(actor, request, versioned=False)

    def reserve_versioned(self, actor, request):
        if type(request) is not ReserveAttemptVersioned or not self.legacy_default:
            raise ServiceError(422, 'invalid_gameplay_request')
        return self._reserve(actor, request, versioned=True)

    def _reserve(self, actor, request, *, versioned):
        try:
            self.registry.verify_all()
        except ReplayError:
            raise ServiceError(503, 'attempt_worker_unavailable') from None

        def run(db, current):
            def execute():
                row = self.wallet._guard(db, current, request.expectedRevision)
                values = json.loads(row['balances'])
                if values[10] <= 0:
                    raise ServiceError(409, 'no_lives')
                if request.level > self.authority._player(db, current)['completed'] + 1:
                    raise ServiceError(409, 'level_locked')
                if any(b < n for b, n in zip(values[2:6], request.starting, strict=True)):
                    raise ServiceError(409, 'insufficient_inventory')
                if db.execute("SELECT 1 FROM gameplay_attempts WHERE player_id=? AND state IN ('Reserved','Started','AwaitingContinuation')",
                              (current.player,)).fetchone():
                    raise ServiceError(409, 'attempt_active')
                if self.legacy_default and not versioned:
                    _, pins_sha, rows = self.registry._workers[self.legacy_approval]
                    level_hash, level_moves = rows[request.level - 1]
                    binding = AttemptVersion(self.legacy_approval, pins_sha,
                                             request.level, level_hash, level_moves)
                    try:
                        self.registry.resolve_metadata(binding)
                    except ReplayError:
                        raise ServiceError(503, 'attempt_worker_unavailable') from None
                else:
                    level = self.wallet.catalog.levels[request.level - 1]
                    if versioned and request.configHash != level.configHash:
                        raise ServiceError(409, 'level_version_not_active')
                    try:
                        binding = self.registry.reserve_binding_metadata(request.level,
                            level.configHash, level.moves)
                    except ReplayError:
                        raise ServiceError(503, 'attempt_worker_unavailable') from None
                attempt_id = uuid.uuid4().hex
                seed = int(hashlib.sha256(('hotr-attempt-seed-v1|' + attempt_id).encode()).hexdigest()[:8], 16) or 1
                db.execute('''INSERT INTO gameplay_attempts
                    (id,player_id,level,config_hash,seed,selected_json,moves,state,created_at,updated_at)
                    VALUES(?,?,?,?,?,?,?,'Reserved',?,?)''',
                    (attempt_id, current.player, request.level, binding.level_sha256, seed,
                     canonical(request.starting), binding.initial_moves, current.now, current.now))
                db.execute('''INSERT INTO campaign_attempt_version126
                    (attempt_id,provenance,approval_sha256,pins_sha256,level,level_sha256,initial_moves)
                    VALUES(?,'new_reservation',?,?,?,?,?)''',
                    (attempt_id, binding.approval_sha256, binding.pins_sha256, binding.level,
                     binding.level_sha256, binding.initial_moves))
                if self.checkpoint:
                    self.checkpoint('AfterBinding')
                return self.wallet._response(db, current, 'attempt.reserve', request, ZERO, attempt_id)
            response = self.authority._command(db, current, 'wallet.reserve', request.commandId,
                                               request.model_dump(), execute)
            # Idempotent retries still verify the persisted binding.
            self._binding(db, current, response['attempt']['attemptId'])
            return response
        return self.wallet._transaction(run, actor)

    def worker_for_attempt(self, actor, attempt_id):
        with self.wallet.database.transaction() as db:
            current = self.authority._transaction_actor(db, actor)
            binding, _ = self._binding(db, current, attempt_id)
        try:
            worker = self.registry.resolve(binding)
        except ReplayError:
            raise ServiceError(503, 'attempt_worker_unavailable') from None
        return binding, worker

    def start(self, actor, attempt_id, request):
        if type(request) is not WalletCommand:
            raise ServiceError(422, 'invalid_gameplay_request')
        verified, _ = self.worker_for_attempt(actor, attempt_id)
        def run(db, current):
            binding, _ = self._binding(db, current, attempt_id)
            if binding != verified:
                raise ServiceError(409, 'attempt_configuration_mismatch')
            return self.wallet._command_in_transaction(db, current, attempt_id, 'start', request)
        return self.wallet._transaction(run, actor)


class CampaignVersionedReplay273:
    """Use the existing receipt/settlement broker, fenced to each saved worker."""

    def __init__(self, attempts, *, dispatcher=False):
        if type(attempts) is not CampaignBoundAttempts273:
            raise ReplayError('invalid_campaign_binding')
        self.attempts = attempts
        self.enabled = True
        self._brokers = {}
        for approval, (worker, pins_sha, _) in attempts.registry._workers.items():
            broker = _BoundReplayBroker(attempts, approval, worker, pins_sha)
            broker.dispatcher = dispatcher
            self._brokers[approval] = broker

    def queue_depth(self):
        return sum(broker.queue_depth() for broker in self._brokers.values())

    def stop_dispatcher(self):
        for broker in self._brokers.values():
            broker.stop_dispatcher()
        # A dispatcher may be executing a worker without an HTTP request. Keep
        # the owner's runtime lock until every such thread has left its commit
        # path; otherwise a replacement service could race the old process.
        while True:
            with_draining = []
            for broker in self._brokers.values():
                with broker._queue_lock:
                    with_draining.append(broker._draining)
            if not any(with_draining):
                return
            time.sleep(.05)

    def _for(self, actor, attempt_id):
        binding, worker = self.attempts.worker_for_attempt(actor, attempt_id)
        broker = self._brokers.get(binding.approval_sha256)
        if broker is None or broker.worker is not worker:
            raise ServiceError(503, 'attempt_worker_unavailable')
        return broker

    def submit(self, actor, attempt_id, kind, request):
        return self._for(actor, attempt_id).submit(actor, attempt_id, kind, request)

    def get(self, actor, attempt_id, command_id):
        return self._for(actor, attempt_id).get(actor, attempt_id, command_id)

    def resume(self, actor, attempt_id, command_id):
        return self._for(actor, attempt_id).resume(actor, attempt_id, command_id)

    def abandon(self, actor, attempt_id, request):
        return self._for(actor, attempt_id).abandon(actor, attempt_id, request)
