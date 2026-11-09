"""Native VK ID code handoff: no HTTPS web callback or unauthenticated credit."""
import tempfile
import unittest
import uuid
from pathlib import Path
from urllib.parse import parse_qs
import base64
import hashlib
import secrets

import httpx
from Crypto.PublicKey import ECC
from fastapi.testclient import TestClient

from hotr_backend.api import create_app
from hotr_backend.vk_provider import VkConfiguration, VkProvider
from hotr_backend.provider_readiness122 import _vk_report
from .test_provider_identity89 import ProviderIdentity89Tests


CONFIG = Path(__file__).resolve().parents[1] / 'config'


class NativeVk209Tests(unittest.TestCase):
    ok = ProviderIdentity89Tests.ok
    signed_identity = ProviderIdentity89Tests.signed_identity
    managed_guest = ProviderIdentity89Tests.managed_guest
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory(prefix='hotr-native-vk209-')
        self.now = 10_000_000
        self.config = VkConfiguration(True, '54867814', '', 'android')
        self.exchanges = []
        self.provider = VkProvider(self.config, httpx.MockTransport(self.provider_http))
        self.app = create_app(Path(self.temp.name) / 'game.sqlite3', CONFIG, lambda: self.now,
                              identity_enabled=True, vk_configuration=self.config, vk_provider=self.provider)
        self.client = TestClient(self.app, raise_server_exceptions=False)
        self.account = self.app.state.authority.provision()
        self.headers = {'Authorization': 'Bearer ' + self.account['token']}

    def tearDown(self):
        self.client.close()
        self.temp.cleanup()

    def provider_http(self, request):
        self.assertEqual(request.url.host, 'id.vk.ru')
        if request.url.path == '/oauth2/auth':
            query = parse_qs(request.url.query.decode())
            self.assertEqual(query['redirect_uri'], ['vk54867814://vk.ru/blank.html'])
            self.assertEqual(query['client_id'], ['54867814'])
            self.assertEqual(parse_qs(request.content.decode()), {'code': ['native-fixture-code']})
            self.exchanges.append(query)
            return httpx.Response(200, json={'access_token': 'fixture-token', 'state': query['state'][0], 'user_id': 12345})
        self.assertEqual(request.url.path, '/oauth2/user_info')
        return httpx.Response(200, json={'user': {'user_id': '12345'}})

    def begin(self):
        response = self.client.post('/v1/identity/vk/link', headers=self.headers,
                                    json={'requestId': uuid.uuid4().hex})
        self.assertEqual(response.status_code, 200, response.text)
        return response.json()

    def code(self, flow, headers=None):
        return self.client.post('/v1/identity/vk/native/code', headers=headers or self.headers,
                                json={'flowId': flow['flowId'], 'state': flow['authState'],
                                      'code': 'native-fixture-code', 'deviceId': 'native-fixture-device'})

    def test_native_configuration_has_no_web_callback_and_uses_sdk_redirect(self):
        with self.assertRaises(ValueError):
            VkConfiguration(True, '54867814', 'https://api.example/v1/identity/vk/callback', 'android')
        flow = self.begin()
        self.assertEqual(flow['authMode'], 'android')
        self.assertEqual(flow['authorizeUrl'], '')
        self.assertEqual(len(flow['authState']), 43)
        with self.app.state.authority.database.connect() as db:
            stored = db.execute('SELECT verifier FROM account_provider_flows WHERE id=?', (flow['flowId'],)).fetchone()
        self.assertEqual(flow['codeChallenge'], VkProvider.challenge(stored['verifier']))
        self.assertEqual(len(flow['codeChallenge']), 43)
        self.assertEqual(self.client.get('/v1/identity/vk/callback', params={'state': flow['authState']}).status_code, 404)
        readiness = _vk_report('https://api.novamind-it.ru', {
            'enabled': True, 'clientId': '54867814', 'redirectUri': '', 'mode': 'android'})
        self.assertTrue(readiness['readyForProviderTest'])
        self.assertFalse(readiness['callbackMatchesOrigin'])

    def test_native_code_is_owner_bound_one_time_and_verifies_provider(self):
        flow = self.begin()
        other = self.app.state.authority.provision()
        denied = self.code(flow, {'Authorization': 'Bearer ' + other['token']})
        self.assertEqual(denied.status_code, 404)
        bad = self.client.post('/v1/identity/vk/native/code', headers=self.headers,
                               json={'flowId': flow['flowId'], 'state': 'A' * 43,
                                     'code': 'native-fixture-code', 'deviceId': 'native-fixture-device'})
        self.assertEqual(bad.status_code, 404)
        self.assertEqual(len(self.exchanges), 0)
        first = self.code(flow)
        self.assertEqual(first.status_code, 200, first.text)
        self.assertEqual(first.json()['phase'], 'Linked')
        repeat = self.code(flow)
        self.assertEqual(repeat.status_code, 200, repeat.text)
        self.assertEqual(repeat.json()['phase'], 'Linked')
        self.assertEqual(len(self.exchanges), 1)
        with self.app.state.authority.database.connect() as db:
            self.assertEqual(db.execute("SELECT COUNT(*) FROM account_provider_links WHERE provider='vk'").fetchone()[0], 1)

    def test_cancelled_native_flow_does_not_exchange_or_link(self):
        flow = self.begin()
        self.assertEqual(self.client.post('/v1/identity/vk/flows/' + flow['flowId'] + '/cancel',
                                          headers=self.headers).status_code, 200)
        response = self.code(flow)
        self.assertEqual(response.status_code, 200)
        self.assertEqual(response.json()['phase'], 'Cancelled')
        self.assertEqual(len(self.exchanges), 0)

    def test_signin_code_only_prepares_target_until_explicit_confirmation(self):
        self.managed_guest()
        pending_key = ECC.generate(curve='P-256')
        public = base64.b64encode(pending_key.public_key().export_key(format='DER')).decode()
        request_id = uuid.uuid4().hex
        begin = self.client.post('/v1/identity/vk/signin', headers=self.headers, json={
            'requestId': request_id, 'publicKey': public,
            'completionDigest': hashlib.sha256(secrets.token_urlsafe(48).encode()).hexdigest()})
        self.assertEqual(begin.status_code, 200, begin.text)
        flow = begin.json()
        self.assertEqual(flow['authMode'], 'android')
        self.assertEqual(flow['authorizeUrl'], '')
        self.assertEqual(self.code(flow).json()['phase'], 'Ready')
        with self.app.state.authority.database.connect() as db:
            self.assertEqual(db.execute("SELECT COUNT(*) FROM account_provider_links WHERE provider='vk'").fetchone()[0], 0)
            self.assertEqual(db.execute("SELECT phase FROM account_provider_signins WHERE id=?", (request_id,)).fetchone()[0], 'Ready')


if __name__ == '__main__':
    unittest.main()
