"""Pure evidence invariants for an automatic finish without manual board moves."""
def final_frame(opening, used, remaining, debits, commands, completed):
    assert type(opening) is int and type(used) is int and 0 < used <= opening <= 40
    assert remaining == opening-used
    assert len(debits) == len(commands) == used
    assert [r['expected_next'] for r in debits] == list(range(opening-1,remaining-1,-1))
    assert all(r['receipt']['action_id'] in completed for r in commands)
    return debits[-1]['frame']
