"""Lock-held ASGI rehearsal on an E: schema126 copy; never binds a listener.

This context refuses the hosted authority path, does no migration, and accepts
no production permit. Its sole purpose is exercising the real HTTP/service
routes before designing an owned VPS cutover.
"""

from contextlib import contextmanager
import json
import os
from pathlib import Path
import secrets
import threading

from .campaign_history_migration271 import expected_schema126
from .operations import _objects
from .replay_versions117 import WorkerRegistry
from .storage import Database
from .wallet_schemas import LevelCatalog


_SECRET = object()
_ROOT = Path(__file__).resolve().parents[2]
_CACHE = (_ROOT / '.verification-cache').resolve()


class _Permit:
    def __init__(self, secret, database, lock, nonce, registry, catalog):
        if secret is not _SECRET:
            raise RuntimeError('isolated_campaign_owner_required')
        self.database, self.lock, self.nonce = database, lock, nonce
        self.registry, self.catalog = registry, catalog
        self.identity = (database.stat().st_dev, database.stat().st_ino)
        self._condition = threading.Condition()
        self._open, self._inflight = True, 0

    def validate(self, path):
        with self._condition:
            if (not self._open or path is None or Path(path).resolve() != self.database
                    or not self.database.is_file()
                    or (self.database.stat().st_dev, self.database.stat().st_ino) != self.identity
                    or not self.lock.is_file() or self.lock.read_text() != self.nonce):
                raise RuntimeError('isolated_campaign_owner_changed')

    def enter(self):
        with self._condition:
            if not self._open:
                return False
            try:
                self.validate(self.database)
            except RuntimeError:
                return False
            self._inflight += 1
            return True

    def leave(self):
        with self._condition:
            self._inflight -= 1
            if not self._inflight:
                self._condition.notify_all()

    def close(self):
        with self._condition:
            self._open = False
            while self._inflight:
                self._condition.wait()


def _preflight(database, registry, catalog):
    from .replay_versions117 import AttemptVersion
    if type(registry) is not WorkerRegistry or [row.level for row in catalog.levels] != list(range(1, 51)):
        raise RuntimeError('isolated_campaign_configuration_invalid')
    registry.verify_all()
    for level in catalog.levels:
        registry.reserve_binding_metadata(level.level, level.configHash, level.moves)
    owned = Database(database, _sdk_commerce125=True, _campaign_versioned126=True)
    with owned.read() as db:
        if tuple(tuple(row) for row in _objects(db)) != expected_schema126():
            raise RuntimeError('isolated_campaign_schema_changed')
        count = db.execute('SELECT COUNT(*) FROM gameplay_attempts').fetchone()[0]
        rows = db.execute('''SELECT a.level,a.config_hash,a.moves,a.continues,a.state,
                            v.provenance,v.approval_sha256,v.pins_sha256,v.level,v.level_sha256,v.initial_moves
                            FROM gameplay_attempts a LEFT JOIN campaign_attempt_version126 v
                            ON v.attempt_id=a.id''').fetchall()
        if len(rows) != count:
            raise RuntimeError('isolated_campaign_attempt_count_changed')
        for row in rows:
            level, digest, moves, continues, state, provenance, approval, pins, bound_level, bound_hash, initial = row
            if (provenance is None or level != bound_level or digest != bound_hash
                    or moves != initial + continues * 5):
                raise RuntimeError('isolated_campaign_attempt_mismatch')
            if provenance == 'terminal_no_replay':
                if state not in ('Won', 'Lost', 'Cancelled', 'Released') or approval is not None or pins is not None:
                    raise RuntimeError('isolated_campaign_terminal_mismatch')
            else:
                registry.resolve_metadata(AttemptVersion(approval, pins, level, digest, initial))
        mismatch = db.execute('''SELECT 1 FROM replay_attempts r JOIN campaign_attempt_version126 v
                                 ON v.attempt_id=r.attempt_id
                                 WHERE v.provenance='terminal_no_replay' OR v.pins_sha256!=r.pins_sha
                                 OR v.level_sha256!=r.level_sha LIMIT 1''').fetchone()
        if mismatch:
            raise RuntimeError('isolated_campaign_replay_mismatch')


@contextmanager
def open_isolated_campaign_application(database_path, catalog_path, registry,
                                       commerce_config_path, *, clock=None):
    """Yield a real ASGI app on a disposable E: copy; never open a socket."""
    database = Path(database_path).resolve()
    catalog_file = Path(catalog_path).resolve()
    commerce_file = Path(commerce_config_path).resolve()
    if (database.drive.upper() != 'E:' or not database.is_relative_to(_CACHE)
            or not database.is_file() or not catalog_file.is_file()
            or not commerce_file.is_file() or not commerce_file.is_relative_to(_CACHE)):
        raise RuntimeError('isolated_campaign_e_drive_copy_required')
    catalog = LevelCatalog.model_validate_json(catalog_file.read_bytes())
    commerce = json.loads(commerce_file.read_text(encoding='utf-8-sig'))
    if commerce.get('verificationMode') != 'sdk_client_reported' or commerce.get('enabled') is not False:
        raise RuntimeError('isolated_campaign_commerce_must_be_disabled')
    lock = database.parent / '.campaign-copy-runtime273.lock'
    nonce = secrets.token_hex(32)
    fd = os.open(lock, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o600)
    try:
        with os.fdopen(fd, 'w', encoding='ascii') as stream:
            stream.write(nonce)
            stream.flush()
            os.fsync(stream.fileno())
        _preflight(database, registry, catalog)
        permit = _Permit(_SECRET, database, lock, nonce, registry, catalog)
        from .api import create_app
        try:
            app = create_app(database_path=database, config_path=_ROOT / 'Backend/config',
                             clock=clock, commerce_config_path=commerce_file,
                             identity_enabled=True, social_enabled=False,
                             notifications_enabled=False, replay_enabled=True,
                             ads_config_path=_ROOT / 'Backend/config/ads.json',
                             _campaign_copy_permit273=permit)
            yield app
        finally:
            permit.close()
    finally:
        # The nonce prevents removing a different owner's lock after replacement.
        if lock.is_file() and lock.read_text() == nonce:
            lock.unlink()
