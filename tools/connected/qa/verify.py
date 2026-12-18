"""Verify two Unity logs against an exported PostgreSQL attempts CSV."""
import csv
from pathlib import Path
import re
import sys

games = ('circuit-runner fuel-flow gear-factory power-rush signal-escape '
         'mechanical-labyrinth lost-memories beacon-survival').split()
attempts = list(csv.DictReader(Path(sys.argv[1]).read_text().splitlines()))
logs = [Path(path).read_text(errors='replace') for path in sys.argv[2:]]
assert len(logs)==2
accounts = {re.search(r'^ACTIVE ACCOUNT (\w+)', s, re.M)[1] for s in logs}
assert len(accounts)==2, 'Require distinct players'
for s in logs:
    assert 'SUBJECTIVE PASS campaign isolation' in s
for game in games:
    starts = [re.findall(r'^START '+game+r' (\d+) (\S+)', s, re.M) for s in logs]
    assert len(starts[0])==1 and starts[0]==starts[1], (game,starts)
    start,config=starts[0][0]
    rows=[row for row in attempts if row['started']==start and row['game']==game]
    assert len(rows)==2 and {row['username'] for row in rows}==accounts
    assert {row['place'] for row in rows}=={'1','2'}
    for row in rows:
        assert row['outcome']=='completed'
        for log in logs:
            match=re.search(r'^RESULT '+game+' '+row['username']+r' completed (\d+) (\d+) (\d+)',log,re.M)
            assert match and match[2]==row['score'] and match[3]==row['mistakes'], (game,row)
    print('PASS',game,start,config,'winner',next(row['username'] for row in rows if row['place']=='1'))
