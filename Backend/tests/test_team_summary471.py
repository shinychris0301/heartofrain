"""Actual ASGI/SQLite team summaries; synthetic trusted progression is explicit.

These read-only facts do not certify gameplay, native UI or a hosted service.
"""
from concurrent.futures import ThreadPoolExecutor
import hashlib
import unittest

from fastapi.testclient import TestClient

from hotr_backend.api import create_app
from tests import test_team_life110 as fixture


class TeamSummary471Tests(unittest.TestCase):
    setUp = fixture.TeamLife110Tests.setUp
    open = fixture.TeamLife110Tests.open
    headers = fixture.TeamLife110Tests.headers
    get = fixture.TeamLife110Tests.get
    post = fixture.TeamLife110Tests.post
    request = fixture.TeamLife110Tests.request
    help = fixture.TeamLife110Tests.help
    finance = fixture.TeamLife110Tests.finance

    def summary(self, user=0):
        return self.get('/v1/teams/' + self.team + '/summary', user)

    def consent(self, user, enabled=True):
        self.post('/v1/profile', user, displayName='Member ' + str(user), leaderboardOptIn=enabled)

    def progress(self, user, count):
        # The existing privileged verifier contract supplies explicitly
        # synthetic fixture clears; the summary cannot accept a client score.
        verifier = self.authority.provision(self.users[user]['playerId'], 'verifier')
        for level in range(1, count + 1):
            response = self.client.post('/internal/v1/verified-first-clear',
                headers={'Authorization': 'Bearer ' + verifier['token']},
                json={'attemptId': fixture.ident(), 'level': level,
                      'proofDigest': hashlib.sha256(('summary471-' + str(level)).encode()).hexdigest()})
            self.assertEqual(response.status_code, 200)

    @staticmethod
    def roster(summary):
        return {row['playerId']: row for row in summary['members']}

    def test_01_public_summary_has_facts_and_no_private_roster_or_membership_token(self):
        outsider = self.authority.provision()
        response = self.client.get('/v1/teams/' + self.team + '/summary',
                                   headers={'Authorization': 'Bearer ' + outsider['token']})
        self.assertEqual(response.status_code, 200)
        public = response.json()
        self.assertFalse(public['isMember'])
        self.assertEqual((public['accessType'], public['requiredLevel']), ('Open', 0))
        self.assertEqual((public['memberCount'], public['capacity']), (7, 50))
        for key in ('members', 'membershipVersion', 'leaveClosesTeam', 'leaveRestrictionReason'):
            self.assertNotIn(key, public)
        old = self.get('/v1/teams/' + self.team)
        self.assertNotIn('weeklyHelps', old)
        self.assertNotIn('score', old)
        self.assertNotIn('weeklyHelps', self.get('/v1/teams')['teams'][0])
        self.assertEqual(self.summary()['membershipVersion'], old['membershipVersion'])

    def test_02_retry_donations_count_once_after_restart_and_no_claim_is_needed(self):
        request = self.request()
        command = fixture.ident()
        first = self.help(request, command=command)
        self.assertEqual(self.help(request, command=command), first)
        self.assertEqual(self.help(request, command=fixture.ident()), first)
        self.help(request, 2)
        expected = self.summary()
        self.assertEqual(expected['weeklyHelps'], 2)
        self.assertEqual(self.roster(expected)[self.users[1]['playerId']]['weeklyHelps'], 1)
        self.assertEqual(self.roster(expected)[self.users[0]['playerId']]['weeklyHelps'], 0)
        self.open()
        self.assertEqual(self.summary(), expected)

    def test_03_monday_utc_boundary_excludes_prior_week_and_resets_at_exact_end(self):
        current = self.summary()
        start = current['weekEndsAt']
        self.now = start - 1
        request = self.request()
        self.help(request, 1)
        self.assertEqual(self.summary()['weeklyHelps'], 1)
        self.now = start
        self.help(request, 2)
        at_start = self.summary()
        self.assertEqual((at_start['weekStartsAt'], at_start['weeklyHelps']), (start, 1))
        self.assertEqual((start // 86400 + 3) % 7, 0)
        self.now = at_start['weekEndsAt'] - 1
        request = self.request()
        self.help(request, 3)
        self.assertEqual(self.summary()['weeklyHelps'], 2)
        self.now += 1
        self.help(request, 4)
        next_week = self.summary()
        self.assertEqual(next_week['weeklyHelps'], 1)
        self.assertEqual(next_week['weekStartsAt'], at_start['weekEndsAt'])
        self.assertEqual(next_week['weekEndsAt'] - next_week['weekStartsAt'], 604800)

    def test_04_score_matches_standings_and_only_opted_in_trusted_progress_counts(self):
        for user in (0, 1, 2):
            self.consent(user)
            self.progress(user, user + 1)
        summary = self.summary()
        entry = self.get('/v1/team-leaderboards-refresh/global')['selfEntry']
        self.assertEqual(summary['score'], entry['score'])
        self.assertEqual(summary['score'], 6)
        self.assertTrue(summary['scoreAvailable'])
        self.assertEqual(summary['scoreSource'], 'server_verified_opted_in_team_completed_levels')
        self.consent(2, False)
        changed = self.summary()
        self.assertEqual(changed['score'], 3)
        private = self.roster(changed)[self.users[2]['playerId']]
        self.assertEqual((private['score'], private['scoreAvailable']), (0, False))
        self.assertEqual(self.get('/v1/team-leaderboards-refresh/global')['selfEntry']['score'], 3)
        self.consent(0, False)
        self.assertFalse(self.summary()['scoreAvailable'])
        self.assertEqual(self.summary()['score'], 0)
        self.assertIsNone(self.get('/v1/team-leaderboards-refresh/global')['selfEntry'])

    def test_05_blocked_and_inactive_donors_are_removed_before_aggregate(self):
        request = self.request()
        self.help(request, 1)
        self.help(request, 2)
        self.post('/v1/blocks/add', playerId=self.users[1]['playerId'])
        with self.authority.database.transaction() as db:
            # Explicit deletion-state fixture; authenticated deletion coverage
            # remains in the existing identity/help suites.
            db.execute("INSERT INTO account_states VALUES(?,'DeletionRequested',?)",
                       (self.users[2]['playerId'], self.now))
        summary = self.summary()
        self.assertEqual(summary['weeklyHelps'], 0)
        self.assertNotIn(self.users[1]['playerId'], self.roster(summary))
        self.assertNotIn(self.users[2]['playerId'], self.roster(summary))

    def test_06_blocked_or_inactive_request_recipient_does_not_leak_activity(self):
        request = self.request(2)
        self.help(request, 1)
        self.assertEqual(self.summary()['weeklyHelps'], 1)
        self.post('/v1/blocks/add', playerId=self.users[2]['playerId'])
        self.assertEqual(self.summary()['weeklyHelps'], 0)
        self.post('/v1/blocks/remove', playerId=self.users[2]['playerId'])
        self.assertEqual(self.summary()['weeklyHelps'], 1)
        with self.authority.database.transaction() as db:
            db.execute("INSERT INTO account_states VALUES(?,'DeletionRequested',?)",
                       (self.users[2]['playerId'], self.now))
        self.assertEqual(self.summary()['weeklyHelps'], 0)

    def test_07_current_roster_excludes_left_and_kicked_donors_and_other_teams(self):
        request = self.request()
        self.help(request, 1)
        self.help(request, 2)
        self.post('/v1/teams/' + self.team + '/leave', 1)
        self.post('/v1/teams/' + self.team + '/members/kick', playerId=self.users[2]['playerId'])
        summary = self.summary()
        self.assertEqual((summary['weeklyHelps'], len(summary['members'])), (0, 5))
        self.post('/v1/teams/' + self.team + '/join', 1)
        self.assertEqual(self.summary()['weeklyHelps'], 1)
        self.post('/v1/teams/' + self.team + '/leave', 1)
        other = self.post('/v1/teams', 1, name='Other team')['teamId']
        self.post('/v1/teams/' + self.team + '/leave', 3)
        self.post('/v1/teams/' + other + '/join', 3)
        other_request = self.post('/v1/teams/' + other + '/life-requests', 1)
        self.post('/v1/teams/' + other + '/life-requests/' + other_request['requestId'] + '/help', 3)
        other_summary = self.get('/v1/teams/' + other + '/summary', 3)
        self.assertEqual(other_summary['weeklyHelps'], 1)
        self.assertEqual(self.summary()['weeklyHelps'], 0)
        self.assertNotIn('members', self.get('/v1/teams/' + self.team + '/summary', 1))

    def test_08_concurrent_reads_are_consistent_and_financial_state_is_unchanged(self):
        request = self.request()
        self.help(request, 1)
        before = self.finance()
        with self.authority.database.connect() as db:
            before_commands = db.execute('SELECT COUNT(*) FROM commands').fetchone()[0]
        with ThreadPoolExecutor(max_workers=4) as pool:
            results = list(pool.map(lambda _: self.summary(), range(12)))
        self.assertTrue(all(result == results[0] for result in results))
        self.assertEqual(self.finance(), before)
        with self.authority.database.connect() as db:
            self.assertEqual(db.execute('SELECT COUNT(*) FROM commands').fetchone()[0], before_commands)

    def test_09_auth_social_and_closed_team_gates_apply(self):
        path = '/v1/teams/' + self.team + '/summary'
        self.assertEqual(self.client.get(path).status_code, 401)
        verifier = self.authority.provision(self.users[0]['playerId'], 'verifier')
        self.assertEqual(self.client.get(path, headers={'Authorization': 'Bearer ' + verifier['token']}).status_code, 403)
        self.assertEqual(self.client.get('/v1/teams/invalid/summary', headers=self.headers()).status_code, 422)
        disabled = create_app(self.path, fixture.CONFIG, lambda: self.now, social_enabled=False)
        with TestClient(disabled) as client:
            self.assertEqual(client.get(path, headers=self.headers()).status_code, 503)
        with self.authority.database.transaction() as db:
            db.execute('UPDATE social_teams SET active=0 WHERE id=?', (self.team,))
        self.assertEqual(self.client.get(path, headers=self.headers()).status_code, 404)

    def test_10_read_resamples_service_time_without_trusting_client_week(self):
        actor = self.authority.authenticate(self.users[0]['token'])
        previous_end = self.summary()['weekEndsAt']
        self.now = previous_end
        result = self.app.state.messaging.team_summary(actor, self.team)
        self.assertEqual((result['serverUtc'], result['weekStartsAt']), (self.now, previous_end))
        ignored = self.get('/v1/teams/' + self.team + '/summary?weekStartsAt=0&score=9999')
        self.assertEqual(ignored, result)
