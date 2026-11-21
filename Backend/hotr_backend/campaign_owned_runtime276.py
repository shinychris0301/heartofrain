"""Explicit owned schema126 launcher; no migration or automatic catalog switch.

The operator must first stop the SDK125 service, audit and migrate its authority
through the separately guarded cutover. This launcher only opens a Ready,
already-migrated owner. The ordinary SDK125 launcher continues to reject 126.
"""

import argparse
from contextlib import contextmanager
import hashlib
import json
import os
from pathlib import Path
import re
import socket
import threading
import time
import uuid

from . import staging105 as staging
from . import staging_sdk126 as sdk
from .campaign_copy_runtime273 import _preflight as check_campaign_history
from .replay_contract import ApprovedWorker
from .replay_versions117 import WorkerRegistry
from .wallet_schemas import LevelCatalog


CONFIG = '.hotr-campaign276.json'
_SECRET = object()


def _digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def _configuration(manifest):
    path = manifest.data_directory / CONFIG
    staging._plain(path)
    staging._require(path.is_file() and path.stat().st_size <= 8192,
                     'campaign276_configuration_required')
    raw = path.read_bytes()
    document = staging._json(raw, 8192)
    required = {'version', 'catalogFile', 'catalogSHA256',
                     'oldApprovalSHA256', 'newBundle', 'newApprovalFile',
                     'newApprovalSHA256'}
    staging._require(set(document) in (required, required | {'legacyReserveDefault'}),
                     'campaign276_configuration_invalid')
    staging._require(type(document.get('legacyReserveDefault', False)) is bool,
                     'campaign276_configuration_invalid')
    staging._require(type(document['version']) is int and document['version'] == 1
                     and all(type(document[key]) is str and re.fullmatch('[0-9a-f]{64}', document[key])
                             for key in ('catalogSHA256', 'oldApprovalSHA256', 'newApprovalSHA256'))
                     and document['oldApprovalSHA256'] == manifest.replay.approval_sha256
                     and document['newApprovalSHA256'] != document['oldApprovalSHA256'],
                     'campaign276_worker_pins_invalid')
    catalog_file = staging._local_path(document['catalogFile'], absolute_required=True)
    new_bundle = staging._local_path(document['newBundle'], absolute_required=True)
    new_approval = staging._local_path(document['newApprovalFile'], absolute_required=True)
    staging._require(new_bundle.resolve() != Path(manifest.replay.bundle).resolve()
                     and new_approval.resolve() != Path(manifest.replay.approval_file).resolve(),
                     'campaign276_distinct_workers_required')
    for item in (catalog_file, new_bundle, new_approval):
        staging._plain(item)
    staging._require(catalog_file.is_file() and 2 <= catalog_file.stat().st_size <= 131072
                     and _digest(catalog_file) == document['catalogSHA256'],
                     'campaign276_catalog_hash_mismatch')
    catalog = LevelCatalog.model_validate_json(catalog_file.read_bytes())
    staging._require([row.level for row in catalog.levels] == list(range(1, 51)),
                     'campaign276_catalog_invalid')
    old = staging._configuration_and_worker(manifest)
    staging._require(old is not None and old.approval_sha256 == document['oldApprovalSHA256'],
                     'campaign276_old_worker_missing')
    new = ApprovedWorker(new_bundle, new_approval, document['newApprovalSHA256'],
                         manifest.data_directory / 'replay-jobs', enabled=True, timeout_seconds=60)
    registry = WorkerRegistry([old, new], document['newApprovalSHA256'])
    registry.verify_all()
    for level in catalog.levels:
        staging._require(level.sourceSHA256 == level.configHash,
                         'campaign276_catalog_source_hash_mismatch')
        registry.reserve_binding_metadata(level.level, level.configHash, level.moves)
    return registry, catalog, raw, catalog_file, document['catalogSHA256']


def _ready(manifest):
    m = staging.read_manifest(manifest)
    staging._require(m.replay.enabled, 'campaign276_old_worker_required')
    owner = staging.ownership_metadata(m)
    staging.owned_database(m)
    staging._require_ads_policy(m)
    policy = sdk._read_policy(m, owner)
    registry, catalog, raw, catalog_file, catalog_sha = _configuration(m)
    check_campaign_history(m.data_directory / staging.DATABASE, registry, catalog)
    return m, owner, policy, registry, catalog, raw, catalog_file, catalog_sha


class _Permit:
    def __init__(self, secret, manifest, owner, policy, registry, catalog,
                 raw, catalog_file, catalog_sha):
        staging._require(secret is _SECRET, 'campaign276_private_permit_required')
        self.manifest, self.policy = manifest, policy
        self.registry, self.catalog = registry, catalog
        self.legacy_reserve_default = json.loads(raw).get('legacyReserveDefault', False)
        self._config_raw, self._catalog_file, self._catalog_sha = raw, catalog_file, catalog_sha
        self._sdk = sdk._Permit(sdk._SECRET, manifest, owner, policy)
        self._condition = threading.Condition()
        self._closed = False
        self._checked_at = time.monotonic()

    def validate(self, database_path):
        self._sdk.validate(database_path)
        staging._plain(self.manifest.data_directory / CONFIG)
        staging._plain(self._catalog_file)
        if ((self.manifest.data_directory / CONFIG).read_bytes() != self._config_raw
                or _digest(self._catalog_file) != self._catalog_sha):
            raise staging.StagingError('campaign276_configuration_changed')

    def enter(self):
        if not self._sdk.enter():
            return False
        with self._condition:
            if self._closed:
                self._sdk.leave()
                return False
            if time.monotonic() - self._checked_at >= 5:
                try:
                    self.validate(self.manifest.data_directory / staging.DATABASE)
                except Exception:
                    self._closed = True
                    self._sdk.leave()
                    return False
                self._checked_at = time.monotonic()
        return True

    def leave(self):
        self._sdk.leave()

    def close(self):
        with self._condition:
            self._closed = True
        self._sdk.close()


@contextmanager
def _application_context(manifest, *, clock=None):
    m = staging.read_manifest(manifest)
    permit, listener, app = None, None, None
    with staging._lock(m, staging.RUNTIME_LOCK, allowed_states=('Ready',)):
        try:
            with staging.root_lock(m, allowed_states=('Ready',)):
                (m, owner, policy, registry, catalog, raw,
                 catalog_file, catalog_sha) = _ready(m)
                listener = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
                if os.name == 'nt':
                    listener.setsockopt(socket.SOL_SOCKET, socket.SO_EXCLUSIVEADDRUSE, 1)
                try:
                    listener.bind(('127.0.0.1', m.port))
                except OSError:
                    raise staging.StagingError('campaign276_loopback_bind_unavailable') from None
                permit = _Permit(_SECRET, m, owner, policy, registry, catalog,
                                 raw, catalog_file, catalog_sha)
                from .api import create_app
                from .rustore_provider import UnavailablePurchaseProvider
                from .vk_provider import VkConfiguration
                app = create_app(database_path=m.data_directory / staging.DATABASE,
                    config_path=staging.CONFIG, clock=clock,
                    commerce_config_path=m.data_directory / sdk.CATALOG,
                    commerce_provider=UnavailablePurchaseProvider(),
                    identity_enabled=True, social_enabled=True, notifications_enabled=False,
                    replay_enabled=True, replay_worker=None,
                    ads_config_path=m.data_directory / staging.ADS,
                    vk_configuration=VkConfiguration(m.vk.enabled, m.vk.client_id,
                                                      m.vk.redirect_uri, m.vk.mode),
                    trusted_client_header='X-Hotr-Verified-Client-IP', service_runtime=True,
                    _campaign_owned_permit276=permit)
                app.state.campaign_socket276 = listener
                app.state.campaign_permit276 = permit
            yield app
        finally:
            if permit is not None:
                permit.close()
            runtime = getattr(app.state, 'service_runtime136', None) if app is not None else None
            if runtime is not None:
                runtime.stop()
            if listener is not None:
                listener.close()


def application_context(manifest, *, clock=None):
    from .staging_versioned_runtime117 import _ApplicationContext
    return _ApplicationContext(_application_context(manifest, clock=clock))


def preflight(manifest):
    m, _, policy, registry, _, _, _, _ = _ready(manifest)
    return {'status': 'campaign276_preflight_passed', 'schemaVersion': 126,
            'oldApprovalSHA256': m.replay.approval_sha256,
            'newApprovalSHA256': registry._active, 'appId': policy['appId'],
            'serviceStarted': False, 'catalogSwitched': False}


def start(manifest, *, run_id=None):
    m = staging.read_manifest(manifest)
    run_id = run_id or uuid.uuid4().hex
    staging._require(type(run_id) is str and re.fullmatch('[0-9a-f]{32}', run_id),
                     'campaign276_run_id_invalid')
    rendezvous = m.data_directory / ('rendezvous-' + run_id + '.json')
    staging._require(not rendezvous.exists(), 'campaign276_rendezvous_exists')
    original_environment = dict(os.environ)
    proof = None
    try:
        os.environ.clear()
        os.environ.update(staging.child_environment(m, original_environment))
        with application_context(m) as app:
            owner = staging.ownership_metadata(m)
            listener = app.state.campaign_socket276
            proof = staging._bytes({'version': 1, 'runId': run_id, 'pid': os.getpid(),
                'host': '127.0.0.1', 'port': listener.getsockname()[1],
                'deploymentId': m.deployment_id, 'nonce': owner['nonce'],
                'schemaVersion': 126, 'oldWorkerRetained': True,
                'activeApprovalSHA256': app.state.replay_broker.attempts.registry._active})
            staging._exclusive(rendezvous, proof)
            import uvicorn
            config = uvicorn.Config(app, host='127.0.0.1', port=m.port,
                                    access_log=False, proxy_headers=False, log_level='warning')
            uvicorn.Server(config).run(sockets=[listener])
    finally:
        if proof is not None and rendezvous.is_file() and rendezvous.read_bytes() == proof:
            rendezvous.unlink()
        os.environ.clear()
        os.environ.update(original_environment)


def main(argv=None):
    parser = argparse.ArgumentParser(description='Owned SDK126 campaign launch; no migration.')
    parser.add_argument('command', choices=('preflight', 'start'))
    parser.add_argument('--manifest', required=True)
    args = parser.parse_args(argv)
    try:
        if args.command == 'preflight':
            result = preflight(args.manifest)
        else:
            start(args.manifest)
            result = {'status': 'campaign276_stopped'}
        print(json.dumps(result, separators=(',', ':')))
        return 0
    except Exception:
        print('{"status":"blocked_campaign276"}')
        return 1


if __name__ == '__main__':
    from .campaign_owned_runtime276 import main as package_main
    raise SystemExit(package_main())
