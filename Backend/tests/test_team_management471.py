"""Actual ASGI/SQLite vacancy discovery and existing removal/unban permissions."""
import unittest

from fastapi.testclient import TestClient

from hotr_backend.api import create_app
from tests import test_messaging as fixture


class TeamManagement471Tests(unittest.TestCase):
    setUp = fixture.MessagingTests.setUp
    tearDown = fixture.MessagingTests.tearDown
    open = fixture.MessagingTests.open
    finance = fixture.MessagingTests.finance
    headers = fixture.MessagingTests.headers
    request = fixture.MessagingTests.request
    post = fixture.MessagingTests.post
    get = fixture.MessagingTests.get
    team = fixture.MessagingTests.team
    join = fixture.MessagingTests.join

    def removed(self, team, user=0, **query):
        return self.get('/v1/teams/' + team + '/removed-members', user, params=query)

    def test_01_available_filter_runs_before_limit_and_keeps_old_wire_contract(self):
        self.app.state.messaging.capacity = 2
        teams = [self.team(owner, 'Rain Garden ' + str(owner)) for owner in (0, 2, 3)]
        ordered = sorted(teams)
        self.join(ordered[0], 1)
        old = self.get('/v1/teams', 4, params={'limit': 1})
        self.assertEqual(old['teams'][0]['teamId'], ordered[0])
        self.assertEqual(set(old), {'teams', 'myTeamId', 'nextCursor', 'hasMore'})
        first = self.get('/v1/teams', 4, params={'availableOnly': 'true', 'limit': 1})
        self.assertEqual([row['teamId'] for row in first['teams']], [ordered[1]])
        self.assertTrue(first['hasMore'])
        self.assertEqual(first['nextCursor'], ordered[1])
        second = self.get('/v1/teams', 4, params={'availableOnly': 'true', 'limit': 1, 'after': first['nextCursor']})
        self.assertEqual([row['teamId'] for row in second['teams']], [ordered[2]])
        self.assertFalse(second['hasMore'])
        self.assertEqual(self.get('/v1/teams', 4), self.get('/v1/teams', 4, params={'availableOnly': 'false'}))

    def test_02_literal_search_can_find_full_teams_and_vacancies_reappear_after_leave(self):
        self.app.state.messaging.capacity = 2
        team = self.team(name='Rain % Garden')
        self.join(team, 1)
        full = self.get('/v1/teams', 2, params={'query': '%', 'availableOnly': 'false'})
        self.assertEqual([row['teamId'] for row in full['teams']], [team])
        self.assertEqual(self.get('/v1/teams', 2, params={'query': team, 'availableOnly': 'true'})['teams'], [])
        self.assertEqual([row['teamId'] for row in self.get('/v1/teams', 2, params={'query': team})['teams']], [team])
        self.post('/v1/teams/' + team + '/leave', 1)
        self.assertEqual([row['teamId'] for row in self.get('/v1/teams', 2, params={'query': '%', 'availableOnly': 'true'})['teams']], [team])
        self.assertEqual(self.get('/v1/teams', 2, params={'query': '_'})['teams'], [])
        self.get('/v1/teams', 2, status=422, params={'availableOnly': 'unknown'})

    def test_03_owner_only_removed_list_and_durable_kick_unban_rejoin_flow(self):
        team = self.team()
        self.join(team, 1)
        self.join(team, 2)
        self.post('/v1/profile/name', 1, displayName='Former member')
        self.get('/v1/teams/' + team + '/removed-members', 3, status=403)
        self.get('/v1/teams/' + team + '/removed-members', 1, status=403)
        command = fixture.ident()
        first = self.post('/v1/teams/' + team + '/members/kick', command=command, playerId=self.players[1])
        self.assertEqual(self.post('/v1/teams/' + team + '/members/kick', command=command, playerId=self.players[1]), first)
        self.assertEqual(self.removed(team)['members'], [{'playerId': self.players[1], 'displayName': 'Former member'}])
        self.join(team, 1, status=403)
        self.get('/v1/teams/' + team + '/removed-members', 1, status=403)
        self.post('/v1/teams/' + team + '/members/unban', 2, status=403, playerId=self.players[1])
        unban = fixture.ident()
        response = self.post('/v1/teams/' + team + '/members/unban', command=unban, playerId=self.players[1])
        self.assertEqual(self.post('/v1/teams/' + team + '/members/unban', command=unban, playerId=self.players[1]), response)
        self.assertEqual(self.removed(team)['members'], [])
        self.assertEqual(self.get('/v1/teams/' + team, 1)['isMember'], False)
        self.join(team, 1)
        self.assertTrue(self.get('/v1/teams/' + team, 1)['isMember'])

    def test_04_removed_list_keyset_and_privacy_filters_apply_before_limit(self):
        team = self.team()
        for user in (1, 2, 3):
            self.join(team, user)
            self.post('/v1/teams/' + team + '/members/kick', playerId=self.players[user])
        ids = sorted(self.players[user] for user in (1, 2, 3))
        page = self.removed(team, limit=1)
        self.assertEqual([row['playerId'] for row in page['members']], ids[:1])
        self.assertEqual((page['nextCursor'], page['hasMore']), (ids[0], True))
        self.post('/v1/blocks/add', playerId=ids[0])
        with self.authority.database.transaction() as db:
            db.execute("INSERT INTO account_states VALUES(?,'DeletionRequested',?)", (ids[1], self.now))
        filtered = self.removed(team, limit=1)
        self.assertEqual([row['playerId'] for row in filtered['members']], ids[2:])
        self.assertFalse(filtered['hasMore'])
        end = self.removed(team, after=ids[2], limit=1)
        self.assertEqual((end['members'], end['nextCursor'], end['hasMore']), ([], ids[2], False))
        self.get('/v1/teams/' + team + '/removed-members', status=422, params={'after': 'bad'})
        self.get('/v1/teams/' + team + '/removed-members', status=422, params={'limit': 0})

    def test_05_owner_transfer_revokes_old_owner_list_and_restart_preserves_removals(self):
        team = self.team()
        self.join(team, 1)
        self.join(team, 2)
        self.post('/v1/teams/' + team + '/members/kick', playerId=self.players[1])
        self.post('/v1/teams/' + team + '/members/transfer', playerId=self.players[2])
        expected = self.removed(team, 2)
        self.get('/v1/teams/' + team + '/removed-members', 0, status=403)
        self.client.close()
        self.open()
        self.assertEqual(self.removed(team, 2), expected)
        self.get('/v1/teams/' + team + '/removed-members', 0, status=403)

    def test_06_removed_route_requires_auth_social_configuration_and_active_team(self):
        team = self.team()
        path = '/v1/teams/' + team + '/removed-members'
        self.assertEqual(self.client.get(path).status_code, 401)
        verifier = self.authority.provision(self.players[0], 'verifier')
        self.assertEqual(self.client.get(path, headers=self.headers(verifier)).status_code, 403)
        disabled = create_app(self.path, fixture.CONFIG, lambda: self.now, social_enabled=False)
        with TestClient(disabled) as client:
            self.assertEqual(client.get(path, headers=self.headers(0)).status_code, 503)
        self.post('/v1/teams/' + team + '/leave')
        self.get(path, status=404)
