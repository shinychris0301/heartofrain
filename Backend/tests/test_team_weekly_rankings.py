"""Weekly Team standings through the authenticated ASGI and SQLite stack."""
from types import SimpleNamespace
import unittest
from unittest.mock import patch

from hotr_backend.messaging import STAGING_QA_TEAM_ID
from tests import test_team_life110 as fixture


class TeamWeeklyRankingsTests(unittest.TestCase):
    setUp = fixture.TeamLife110Tests.setUp
    open = fixture.TeamLife110Tests.open
    headers = fixture.TeamLife110Tests.headers
    get = fixture.TeamLife110Tests.get
    post = fixture.TeamLife110Tests.post
    request = fixture.TeamLife110Tests.request
    help = fixture.TeamLife110Tests.help
    finance = fixture.TeamLife110Tests.finance

    def standings(self, user=0, scope='global', **query):
        return self.get('/v1/team-leaderboards-weekly/' + scope, user, params=query)

    def consent(self, user, enabled=True):
        self.post('/v1/profile', user, displayName='Member ' + str(user), leaderboardOptIn=enabled)

    def form_team(self, owner, donor, *, name):
        for user in (owner, donor):
            self.post('/v1/teams/' + self.team + '/leave', user)
        team = self.post('/v1/teams', owner, name=name, badgeId='oak')['teamId']
        self.post('/v1/teams/' + team + '/join', donor)
        self.consent(owner)
        requests = '/v1/teams/' + team + '/life-requests'
        request = self.post(requests, owner)
        self.post(requests + '/' + request['requestId'] + '/help', donor)
        return team

    def test_week_boundary_duplicate_donation_and_reads_preserve_receipts(self):
        self.consent(0)
        empty = self.standings()
        self.assertEqual((empty['entries'], empty['hasTeam'], empty['hasSelfEntry'], empty['selfEntry']), ([], True, False, None))
        self.assertEqual(empty['scoreSource'], 'server_verified_weekly_team_helps')
        self.assertFalse(empty['rewardGranted'])
        self.assertEqual((empty['weekStartsAt'] // 86400 + 3) % 7, 0)
        self.assertEqual(empty['weekEndsAt'] - empty['weekStartsAt'], 604800)
        self.now = empty['weekEndsAt'] - 1
        request = self.request()
        first = self.help(request, 1, command='1' * 32)
        self.assertEqual(self.help(request, 1, command='1' * 32), first)
        self.assertEqual(self.help(request, 1), first)
        page = self.standings()
        self.assertEqual(page['selfEntry'], {'teamId': self.team, 'name': 'Life Team', 'badgeId': 'oak', 'score': 1, 'memberCount': 7, 'rank': 1})
        self.assertEqual(page['entries'], [page['selfEntry']])
        self.assertEqual(page['serverUtc'], self.now)
        self.now += 1
        self.assertEqual(self.standings()['entries'], [])
        self.help(request, 2)
        snapshot = self.finance()
        with self.authority.database.read() as db:
            receipts = [tuple(row) for row in db.execute('SELECT * FROM team_life_donations ORDER BY event_id')]
            commands = [tuple(row) for row in db.execute('SELECT * FROM commands ORDER BY rowid')]
        self.open()
        current = self.standings(weekStartsAt=0, score=9999)
        self.assertEqual((current['weekStartsAt'], current['selfEntry']['score']), (page['weekEndsAt'], 1))
        summary = self.get('/v1/teams/' + self.team + '/summary')
        self.assertEqual((current['weekStartsAt'], current['selfEntry']['score']), (summary['weekStartsAt'], summary['weeklyHelps']))
        self.assertEqual(self.finance(), snapshot)
        with self.authority.database.read() as db:
            self.assertEqual([tuple(row) for row in db.execute('SELECT * FROM team_life_donations ORDER BY event_id')], receipts)
            self.assertEqual([tuple(row) for row in db.execute('SELECT * FROM commands ORDER BY rowid')], commands)

    def test_visibility_filters_donor_recipient_current_roster_and_owner_consent(self):
        self.consent(0)
        request = self.request(3)
        self.help(request, 1)
        self.help(request, 2)
        self.assertEqual(self.standings()['selfEntry']['score'], 2)
        self.post('/v1/blocks/add', 1, playerId=self.users[0]['playerId'])
        entry = self.standings()['selfEntry']
        self.assertEqual((entry['score'], entry['memberCount']), (1, 6))
        self.post('/v1/blocks/add', playerId=self.users[3]['playerId'])
        self.assertEqual(self.standings()['entries'], [])
        self.post('/v1/blocks/remove', playerId=self.users[3]['playerId'])
        self.post('/v1/teams/' + self.team + '/leave', 2)
        self.assertEqual(self.standings()['entries'], [])
        self.post('/v1/teams/' + self.team + '/join', 2)
        self.assertEqual(self.standings()['selfEntry']['score'], 1)
        with self.authority.database.transaction() as db:
            db.execute("INSERT INTO account_states VALUES(?,'DeletionRequested',?)", (self.users[3]['playerId'], self.now))
        self.assertEqual(self.standings()['entries'], [])
        with self.authority.database.transaction() as db:
            db.execute('DELETE FROM account_states WHERE player_id=?', (self.users[3]['playerId'],))
        self.assertEqual(self.standings()['selfEntry']['score'], 1)
        with self.authority.database.transaction() as db:
            db.execute("INSERT INTO account_states VALUES(?,'DeletionRequested',?)", (self.users[2]['playerId'], self.now))
        self.assertEqual(self.standings()['entries'], [])
        with self.authority.database.transaction() as db:
            db.execute('DELETE FROM account_states WHERE player_id=?', (self.users[2]['playerId'],))
        self.post('/v1/blocks/add', playerId=self.users[2]['playerId'])
        self.assertEqual(self.standings(2)['entries'], [])
        self.assertTrue(self.standings(2)['hasTeam'])
        self.post('/v1/blocks/remove', playerId=self.users[2]['playerId'])
        self.consent(0, False)
        self.assertEqual(self.standings(2)['entries'], [])
        self.assertTrue(self.standings(2)['hasTeam'])

    def test_ties_page_before_self_lookup_and_leader_region(self):
        self.consent(0)
        request = self.request()
        self.help(request, 1)
        self.help(request, 2)
        second = self.form_team(3, 4, name='Orchard Team')
        third = self.form_team(5, 6, name='Courtyard Team')
        for user, country in ((0, 'RU'), (3, 'US'), (5, 'RU')):
            self.post('/v1/region', user, regionCode=country)
        first = self.standings(4, limit=1)
        self.assertEqual([(r['teamId'], r['score'], r['rank']) for r in first['entries']], [(self.team, 2, 1)])
        self.assertEqual((first['selfEntry']['teamId'], first['selfEntry']['rank'], first['nextOffset'], first['hasMore']), (second, 2, 1, True))
        rest = [self.standings(4, offset=offset, limit=1) for offset in (1, 2)]
        self.assertEqual({page['entries'][0]['teamId'] for page in rest}, {second, third})
        self.assertEqual([page['entries'][0]['rank'] for page in rest], [2, 2])
        self.assertEqual(next(page['entries'][0] for page in rest if page['entries'][0]['teamId'] == second), first['selfEntry'])
        self.assertFalse(rest[-1]['hasMore'])
        regional = self.standings(scope='regional')
        self.assertEqual((regional['regionCode'], [row['teamId'] for row in regional['entries']]), ('RU', [self.team, third]))
        self.assertEqual(self.get('/v1/team-leaderboards-weekly/regional', 4, 409)['error'], 'region_required')
        self.assertEqual(self.get('/v1/team-leaderboards-refresh/global')['entries'][0]['score'], 0)

    def test_qa_team_omitted_before_ranking_and_self_lookup(self):
        hidden_uuid = SimpleNamespace(uuid4=lambda: SimpleNamespace(hex=STAGING_QA_TEAM_ID))
        with patch('hotr_backend.messaging.uuid', hidden_uuid):
            self.assertEqual(self.form_team(3, 4, name='Hidden staging team'), STAGING_QA_TEAM_ID)
        self.consent(0)
        self.help(self.request(), 1)
        page = self.standings(4)
        self.assertEqual([(row['teamId'], row['rank']) for row in page['entries']], [(self.team, 1)])
        self.assertEqual((page['hasTeam'], page['hasSelfEntry'], page['selfEntry']), (True, False, None))

    def test_query_and_authentication_guards(self):
        route = '/v1/team-leaderboards-weekly/global'
        self.assertEqual(self.client.get(route).status_code, 401)
        self.get('/v1/team-leaderboards-weekly/friends', status=422)
        for query in ('offset=-1', 'offset=10001', 'limit=0', 'limit=101'):
            self.get(route + '?' + query, status=422)
        self.open(enabled=False)
        self.get(route, status=503)
