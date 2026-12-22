"""Route new research output without rewriting completed campaign archives."""
MAX_RESEARCH_TARGET = 800


def span_for_target(target):
    assert 301 <= target <= MAX_RESEARCH_TARGET, 'Unsupported campaign target'
    end=((target-1)//100+1)*100
    return f'{end-99}_{end}'

def span_for_state(state):
    level=state['current_level']
    target=state.get('target_level', min(level, MAX_RESEARCH_TARGET))
    span=span_for_target(target)
    first,last=map(int,span.split('_'))
    assert first <= level <= last+1, 'State outside selected campaign phase'
    return span
