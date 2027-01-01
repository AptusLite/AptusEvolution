# Swimming and Symmetry: a design for step four

**Status:** built, tried by Brendan, and committed on 1 January 2027 (a5f01b9). Section 11 has the results.

**Goal:** let creatures become more lifelike, with fronts, backs and balance, without ever telling them to.

**The rule stays the same:** we never reward symmetry, or a head, or any shape. We only make shape *matter*, as it does in real water, and see what natural selection makes of it.

---

## 1. Why nothing looks like an animal yet

Brendan spotted that nothing in our world encourages symmetry. There are two reasons:

1. **Shape does not matter.** Bodies slide in any direction without turning, and a tail pushes equally well wherever it is. A jumble swims as well as a fish.
2. **Swimming hardly matters either.** Only about 1 organism in 20 swims, as most mouths do well enough sitting still among the leaves.

The trials showed that fixing only the first is not enough. Both need to change.

## 2. Water: four simple facts

These replace today's speed rule, which is just tails divided by weight.

- **A body faces the way it swims.** It turns to change direction. The top of the body, as drawn in the Organism Viewer, is its front.
- **Water resists the front.** The wider the body, the slower it goes.
- **A tail needs clear water behind it.** If part of its own body is in the way, it pushes against itself and goes nowhere.
- **An off-centre push is partly wasted.** It makes the body veer, so a lopsided swimmer is slow and goes in circles.

In a test with two cells and the same single tail:

| Body | Speed | Different squares visited in 600 steps |
|---|---|---|
| Tail behind the mouth | 1.0 | 302 |
| Tail beside the mouth | 0.33 | 41 |

Plants do not swim, so none of this affects them. They stay free to spread towards the light.

## 3. A reason to travel

**Food lasts five times longer**, so it has time to sink through the open water below the plants. That gives swimmers somewhere to go that a still mouth cannot reach.

This is a change to one number. The Food Exp slider already controls it.

## 4. Mirrored parts

Parts are numbered 1 to 3. The numbers **4 to 6 mean the same parts, grown on both sides of the body**:

    T^1<4 , M^M^S        S S S
                         M M M
                         M M M
                           T

Part 1 is a column of two mouths and a spike. It is grown once in the middle and then once on each side, with a tail behind.

- One mutation can now improve both sides at once, as with our own arms and legs.
- Both sides grow together, so the young are balanced too.
- **This only makes symmetry easy to reach. It does not make it any better.** Section 7 shows how I check that.

## 5. Seeing it happen

**Largest alive** says little about complexity, as Brendan pointed out. So the main window would also show:

- **Most kinds of cell in one body**, as a simple measure of complexity
- **Swimmers**, and how many of them are fully symmetrical
- **Swimmers with a head**: mouths, eyes or spikes at the front and the tail behind

In the Tree of Life, the strip of ancestors would **outline the cells that changed** at each stage, so that it reads as one creature changing.

---

## 6. What the trials showed

All were run in a scratch copy, for 100,000 steps, and measured over the second half.

### Heads evolve

**Open water worlds** (food lasts five times longer, and in 6 worlds of each kind the sunlight was thinner too)

| | Today's swimming (18 worlds) | New swimming (24 worlds) |
|---|---|---|
| Worlds where swimmers tended to have heads* | 8 | **21** |
| Swimmers that are fully symmetrical, on average** | 3% | **15%** |
| Worlds with at least a fifth of swimmers symmetrical | 1 | **6** |
| Worlds that died out | 0 | 0 |

\* On average, mouths, eyes and spikes were nearer the front than the tails were.
\*\* Of those with four or more cells, leaving out straight lines, which are symmetrical whatever they do.

- **Heads are the clear result.** Nobody told them to put mouths at the front.
- **Symmetry is promising, but not proven.** In the best worlds 81% and 87% of swimmers were symmetrical, but in most there were hardly any. A difference like this could still partly be luck.

**The body drawn above was not designed by anyone.** It was the most common swimmer in one of those worlds: three spikes in front, six mouths behind them, and a tail in the middle at the back. Another world came up with a flying wing, a wide scoop of mouths with its tail in the centre:

    M M M T M M M

### Swimmers are the complex ones

I also made a dark tank where food falls everywhere and life begins as a swimmer. **Heads appeared in all 12 tanks that had the full new swimming.** Symmetry was only slightly more common.

Most organisms in the tank were large, with 6 or more cells, even with today's swimming. That is not because swimmers there grew much larger (12 cells on average, against 9 in our sunlit worlds). It is because nearly everything there swam, and there were no small plants.

So one way to a more complex world is **more creatures that have to move for a living**. Sitting in the sun asks very little of a body.

### What did not work

- **Turning and width alone:** symmetry did not appear. The winners carried tails in front, which is why a tail now needs clear water behind it.
- **The full physics without longer lasting food:** no clear sign of heads or symmetry, probably because there was little reason to travel.
- **Thinner sunlight:** no clear benefit over longer lasting food, so it is left out.
- **Gentler mutations**, which move one cell and leave the rest in place: families did look more alike. After five changes, creatures kept 62% to 71% of their ancestor's body, against 55%. But they were no larger or more varied, and 3 worlds of 20 died out, against none of 20 without them. **I suggest leaving them out for now.**

### What to be honest about

- **Bodies did not get bigger in open water.** 38% of organisms had 6 or more cells, against 43% with today's swimming.
- **The worlds were healthier.** About 1,900 organisms were alive on average, against 1,200.

---

## 7. How we will know it worked

Ten worlds of 200,000 steps, looking at the second half of each:

1. **No world dies out**, and at least 8 of 10 keep three or more ways of life
2. **Heads:** swimmers tend to have them in at least 8 of 10 worlds, and more often than with today's swimming
3. **Symmetry:** clearly more common than in both of these:
   - the same worlds with **mirrored parts but today's swimming**. If symmetry is as common there, mirroring did it and not natural selection
   - the same worlds with **the new swimming but no mirrored parts**
4. **Hunters last** at least as well as today
5. **It still draws at full speed**

If symmetry fails its test, I will say so. Heads and honest swimming would still be worth having.

## 8. Order of work

1. Facing, water and balance
2. Mirrored parts
3. Longer lasting food, then tuning
4. The new counts, and outlines in the ancestor strip
5. The full test with both controls
6. **Stop, for you to run it**

**Nothing is committed until you have tried it and asked.**

## 9. What could go wrong

- **Bodies crossing each other.** Large bodies now swing round when they turn. They can already overlap as they pass, and this may make it more noticeable.
- **The edges.** A long body turning beside a wall has to be nudged back inside. The trial did this without any trouble.
- **Saved histories** still open, but some old swimmers would be poor ones under the new rules. The viewer only shows their shape, so nothing breaks.

## 10. Left for later

- **Different regions**, such as shallows, dark depths and rocky barriers. After these trials I am keener on this than before, as it is another way to give creatures a reason to travel. **I suggest it as the next step.**
- **Swimming that costs energy**, so that waste hurts even more
- **Scent and signals**
- **Parts inside parts**, for limbs with fingers

---

## Two choices for Brendan

1. **Should food last five times longer by default?** I suggest yes. Without it, there was no clear sign of either heads or symmetry. You would see more red food drifting in the deep.
2. **Are you happy to build this while symmetry is promising rather than certain?** I suggest yes. Heads alone make creatures more lifelike, and the full test will settle the rest.

---

## 11. Results

Brendan chose yes to both. Ten worlds of each kind, 200,000 steps, looking at the second half:

| | Today's swimming, with mirrored parts | New swimming, no mirrored parts | **This design** |
|---|---|---|---|
| Worlds that died out | 1 | 0 | **0** |
| Worlds where swimmers tended to have heads | 6 of the 9 that lived | 9 of 10 | **9 of 10** |
| Swimmers that are fully symmetrical, on average | 12% | 0.2% | **16%** |
| Worlds with at least a fifth of swimmers symmetrical | 1 of the 9 that lived | 0 | **3** |
| Organisms alive, on average | 1,675 | 2,064 | **1,375** |
| Hunters alive, on average | 162 | 205 | **120** |
| Fewest plants in any world | 119 in those that lived | 439 | **8** |

Food lasted five times longer in all of them.

- **Heads: passed.** With the new swimming, 18 of 20 worlds had them.
- **Symmetry: not passed.** It needs mirrored parts, and with those it was nearly as common under today's swimming. So mirroring makes symmetry possible, but I cannot show that natural selection favours it.
- **Survival: passed, but only just.** No world died out, and all kept three or more ways of life. But plants fell below 100 in four of the ten, and to 8 in one. Without mirrored parts that never happened, so they are the likely cause.
- **Hunters: not passed.** There were fewer than with today's swimming.
- **Complexity: no change.** Swimmers had just under 4 kinds of cell in all three.
- **Speed: no change.**

**Decision:** Brendan chose to keep mirrored parts, knowing that they make worlds wilder.
