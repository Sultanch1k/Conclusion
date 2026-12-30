"""Offline protocol 37 size accounting, excluding transport and message framing."""
import json
from pathlib import Path
from struct import calcsize

PLAN = json.loads(Path(__file__).with_name('plan47.json').read_text())
PACKET, RESERVE = 1180, 48
PREFIX = calcsize('<ddBB?Ifff')
POSE = calcsize('<fffHBBBHb6B')
PERSON = 1 + POSE
BEAST = calcsize('<BHB5B')
SMALL = calcsize('<hhhH')


def checked(value, maximum=255):
    if not isinstance(value, int) or not 0 <= value <= maximum:
        raise ValueError(value)
    return value


def admits(connected, seats=8):
    return checked(connected) < checked(seats, PLAN['target'])


def budget(players, wild, own, *, dedicated=True):
    """Link.Picture reserve assuming every member has a pose."""
    mask = (checked(wild) + 7) // 8
    return PACKET - RESERVE - mask - PERSON * (checked(players) + dedicated + checked(own))


def snapshot(players, wild, family_ids, own, visible=(), *, dedicated=True):
    """Visible beasts nearest first (True for bandit); family IDs in send order."""
    room = budget(players, wild, own, dedicated=dedicated)
    if len(visible) > wild:
        raise ValueError('visible count')
    size = 2 + (wild + 7) // 8 + PERSON * players
    for bandit in visible:
        cost = BEAST + (POSE if bandit else SMALL)
        if cost > room:
            break
        room -= cost
        size += cost
    sent = 0
    for index in family_ids:
        checked(index, 254)
        if size + PERSON > PACKET:
            break
        size += PERSON
        sent += 1
    return PREFIX + size + 1, sent


if __name__ == '__main__':
    for count in PLAN['trial']['stages']:
        kin = PLAN['trial']['kinPerPlayer']
        print(count, budget(count, 31, kin), snapshot(count, 31, range(kin), kin))
