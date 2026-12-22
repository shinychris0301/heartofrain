"""Admit an unchanged or small native entry bonus before any board dispatch."""
MAX_OPENING_MOVES = 42


def settled_budget(initial, samples):
    assert len(samples)==2 and samples[0]==samples[1], 'Opening counter did not settle twice'
    value=samples[0]
    assert type(value) is int and 1<=initial<=value<=MAX_OPENING_MOVES and value-initial<=5, 'Unexpected zero-input opening budget change'
    return value
