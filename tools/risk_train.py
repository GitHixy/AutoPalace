"""Trains the risk model on risk_data.py's examples and says how much better than plain HP it sees danger coming.

    "E:/Deep Dungeon Data/training/venv/Scripts/python" tools/risk_train.py <examples.npz>

Every score comes from players the model wasn't trained on. "Warned": of the times HP fell under 30%, how many had an alarm in
the 10 seconds before, when every method may raise the alarm for the same share of the fighting time.
"""
import collections, sys
import numpy as np
from sklearn.ensemble import HistGradientBoostingClassifier
from sklearn.linear_model import LogisticRegression
from sklearn.metrics import average_precision_score, roc_auc_score
from sklearn.model_selection import GroupKFold
from sklearn.pipeline import make_pipeline
from sklearn.preprocessing import StandardScaler

d = np.load(sys.argv[1])
x, y, who, floor, names = d["x"], d["y"], d["who"], d["floor"], list(d["features"])
monsters = [m.split() for m in d["monsters"]]
HP, ON_US = names.index("hp"), names.index("on_us")
ORTHOS = x[:, names.index("orthos")] > 0


def strength(rows, target):
    """How often each monster was on someone before danger; one seldom met counts as average."""
    seen, bad, mean = collections.Counter(), collections.Counter(), target[rows].mean()
    for i in rows:
        for m in set(monsters[i]):
            seen[m] += 1
            bad[m] += target[i]
    rate = {m: (bad[m] + 200 * mean) / (seen[m] + 200) for m in seen}
    return np.array([[max((rate.get(m, mean) for m in ms), default=mean), sum(rate.get(m, mean) for m in ms)] for ms in monsters])


def trees():
    return HistGradientBoostingClassifier(max_iter=200, learning_rate=0.05, max_leaf_nodes=15, min_samples_leaf=200, l2_regularization=5.0, random_state=0)


scores = {k: np.zeros(len(y)) for k in ("HP alone", "HP and how many on us", "logistic, everything", "trees, everything", "trees and which monsters")}
fold_of = np.zeros(len(y), int)
for k, (train, test) in enumerate(GroupKFold(5).split(x, y, who)):
    fold_of[test] = k
    scores["HP alone"][test] = 1 - x[test, HP]
    two = [HP, ON_US]
    scores["HP and how many on us"][test] = make_pipeline(StandardScaler(), LogisticRegression(max_iter=500)).fit(x[train][:, two], y[train]).predict_proba(x[test][:, two])[:, 1]
    scores["logistic, everything"][test] = make_pipeline(StandardScaler(), LogisticRegression(max_iter=500)).fit(x[train], y[train]).predict_proba(x[test])[:, 1]
    scores["trees, everything"][test] = trees().fit(x[train], y[train]).predict_proba(x[test])[:, 1]
    # The training rows' own monster rates come from the other half, or the model would trust them too much.
    half = np.isin(who[train], np.unique(who[train])[::2])
    a, b = train[half], train[~half]
    own = np.zeros((len(y), 2))
    own[a], own[b] = strength(b, y)[a], strength(a, y)[b]
    own[test] = strength(train, y)[test]
    xm = np.hstack([x, own])
    scores["trees and which monsters"][test] = trees().fit(xm[train], y[train]).predict_proba(xm[test])[:, 1]

# One danger: consecutive seconds of it on one floor.
start = y & ~np.r_[False, y[:-1] & (floor[1:] == floor[:-1])]
episode = np.where(y, np.cumsum(start), 0)
print(f"{len(y)} seconds, {y.sum()} before danger, {start.sum()} dangers, {len(np.unique(who))} installations")


def warned(score, share, rows):
    alarm = score >= np.quantile(score[rows], 1 - share)
    all_of = np.unique(episode[rows & y])
    return len(np.unique(episode[rows & y & alarm])) / max(1, len(all_of))


for title, rows in (("both dungeons", np.ones(len(y), bool)), ("Orthos", ORTHOS), ("Palace", ~ORTHOS)):
    print(f"\n{title}: {len(np.unique(episode[rows & y]))} dangers\n{'':27}{'AUC':>6}{'AP':>7}   warned with alarms 1% / 2% / 5% of the time   AP by group of players")
    for name, s in scores.items():
        folds = [average_precision_score(y[rows & (fold_of == k)], s[rows & (fold_of == k)]) for k in range(5) if y[rows & (fold_of == k)].any()]
        print(f"{name:27}{roc_auc_score(y[rows], s[rows]):6.3f}{average_precision_score(y[rows], s[rows]):7.3f}   "
              + " / ".join(f"{warned(s, share, rows):.0%}" for share in (.01, .02, .05)) + "   " + " ".join(f"{f:.2f}" for f in folds))
best = scores["trees and which monsters"]
print("\nsays -> happened:", " | ".join(f"{best[m].mean():.1%} -> {y[m].mean():.1%} ({m.sum()} s)" for lo, hi in ((0, .01), (.01, .05), (.05, .15), (.15, .4), (.4, 1))
                                          if (m := (best >= lo) & (best < hi)).any()))
