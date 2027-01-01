# Aptus Evolution: Resting Seeds

**Status:** for Brendan to review. Tried in a scratch copy, and not in the program. **My advice is not to build it yet** (section 5).

## 1. The idea

In [Regions](<DESIGN - Regions.md>), one world died because fast swimmers ate nearly every leaf, and then everything starved. Many real plants survive hard times as seeds that lie still and sprout later. I hoped the same would let our plants come back.

## 2. How it would work

Any organism could leave resting seeds, not only plants. Two new genes decide how it uses them:

| Gene | What it does | At the start |
|---|---|---|
| Resting share | How many of its young begin as resting seeds | 0%, so evolution has to find it |
| Resting time | The shortest time they rest | 3,000 steps |

- **Cost:** a seed costs its parent the same as any other child, and slowly uses up its store of energy. If that runs out, it dies and becomes food.
- **Safety:** nothing can eat a resting seed.
- **Waking:** after its resting time, it sprouts once there is room and no leaf shades it. A gap in the leaves is a sign that there is light to spare. Real seeds do this too.
- **Energy:** none is made from nothing, as now.

I also tried seeds that sink onto the ledges and sea floor, and rise again to sprout. They did no better, so the simpler kind is the one described here.

## 3. What I found

All worlds had rock and ran for 100,000 steps. "Close call" means fewer than 100 organisms with a leaf were left at some point after step 20,000. The last column is after I removed every organism with a leaf, to see how long it took to get back to 100.

| | Worlds | Close calls | Organisms | Common species | Back after a disaster |
|---|---|---|---|---|---|
| No seeds | 24 | 2 | 1,937 | 45 | 1,200 steps |
| 20% of young rest, fixed | 24 | 1 | 1,781 | 40 | **100 steps** |
| 30% at the start, free to evolve | 24 | **5** | 1,515 | 34 | **100 steps** |

Five kinds were also tried in twelve worlds each, with the gene starting at 0%, as designed:

| | Close calls | Resting share by the end |
|---|---|---|
| No seeds | 2 of 12 | none |
| Four kinds of seed | 7 of 48 | 0.4% to 0.6% |

- **Seeds are superb after a sudden disaster.** Plants came back about twelve times sooner.
- **They do not prevent overgrazing,** which is what they were for. It happens slowly, and the sprouts are eaten too. Close calls were too few to tell the kinds apart.
- **The gene changed too slowly to judge.** The share stayed where it began, whether that was 0% or 30%. I first took this to mean that evolution had no use for seeds. That was wrong: the gene changed less than once in a whole run of a family line. Section 3a has a fairer test.
- **Plants can already come back without seeds.** When every leaf was removed, leaves evolved again from other creatures in 35 of 36 worlds.

## 3a. A fairer test

In 16 mature worlds, I gave every creature a resting share of almost none, 10% or 30% at random, and counted their descendants 16,000 steps later:

| Almost none | 10% | 30% |
|---|---|---|
| 38% | **44%** | 19% |

**A few resting seeds are slightly better than none, and many are worse.** So evolution could find a use for them after all, though a small one. Where the share could change a little at every birth, beginning at 10%, it stayed near 10% in twelve worlds. Plants still came back quickly after a disaster, but 2 of the 12 had close calls, so they still do not prevent overgrazing.

## 4. Would winters give them a purpose?

In nature, seeds are mostly an answer to bad seasons, and our light never changes. So I tried a year of 8,000 steps, with light falling to a tenth in winter and nearly doubling in summer. Twelve worlds each:

| | Died out | Close calls | Common species |
|---|---|---|---|
| Winters, no seeds | 1 | 3 | 43 |
| Winters, seeds from 0% | 0 | **0** | 41 |
| Winters, seeds from 30% | 0 | **9** | 30 |

The middle row is promising, but fewer than 1% of the young rested there, so it may well be luck. Too many seeds clearly did harm.

## 5. My advice

**Leave seeds out for now.** They would add two genes and a new kind of thing to the world for a small gain, without fixing the problem they were meant to fix. They are worth another look if we add seasons.

Two other ideas came from Brendan's own observations, and I think both go closer to *simplicity to complexity*:

1. **Parental care.** Of bodies with 5 to 7 cells, only 14% of the young reached adulthood, mostly because they starved. Every parent now shares half its spare energy. Let that share evolve, so that some can have many cheap young, and others a few well-fed ones. This may be what holds complex bodies back.
2. **Parts that change one copy at a time.** At present, one mutation can turn three leaves into three mouths. Usually changing one copy would keep families looking like families. An earlier and broader try at gentler mutations led to 3 of 20 worlds dying out, so this needs a careful test.

Parental care has since been built: see [DESIGN - Parental Care](<DESIGN - Parental Care.md>).

## 6. If we do build seeds

Ten worlds of 200,000 steps against the same worlds without seeds:

- No world dies out, and there are fewer close calls
- At least as many common species, hunters and swimmers
- The resting share rises by itself from nought, which would show that evolution has a use for it
- Seeds can be seen in the world, and clicked, like everything else
