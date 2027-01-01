# Eyes and Behaviour: a design for step two

**Status:** built on 2027-01-01, with both suggestions at the end accepted. Sections 1 to 10 are the design as approved. **Section 11 says what changed while building, and how it turned out.**

**Goal:** let organisms see, and let evolution decide what they do about it: chase, flee, forage or ignore.

The rule stays the same: **we never write "hunt" or "run away" into the program.** We give organisms an eye and a short list of reactions. Which reactions are any good is for natural selection to find out.

This time I tried the ideas in a scratch copy first, so the numbers here have been tested, not only worked out on paper. Section 6 has the results.

---

## 1. A new cell: the eye

| Letter | Cell | What it does | Cost to grow | Energy per step | Weight | Colour |
|---|---|---|---|---|---|---|
| `E` | Eye | Sees what is nearby | 6 | 0.008 | 0.5 | Pink |

- It sees **12 squares** in every direction, counted in steps across and down.
- It looks around every 10 steps, so reactions are quick but not instant.
- It does not see its own body, its parent or its children.
- One eye is enough. More eyes add nothing, except a spare if one is bitten off.
- It costs as much to run as a tail, so an eye has to earn its keep.

An eye can be lost like any other cell. A blinded organism goes back to wandering until it heals.

## 2. Reaction genes

The genetic code gains one more part at the end:

    S>M>T<^E | RANDOM | 120 | 20 | S-F+

Each reaction is two characters: **what it sees**, then **`+` to go towards it or `-` to go away**.

| It can see | Letter |
|---|---|
| Any type of cell | `L` `M` `T` `S` `H` `E` |
| Food | `F` |

They are read from left to right, and **the first one in sight wins**. So `S-F+` means: *if there is a spike in sight, get away from it. Otherwise, go to the nearest food.* With nothing in sight, it wanders as it does now.

Some lists that could evolve:

| Reactions | What it would look like |
|---|---|
| `F+` | A forager |
| `L+` | A grazer that seeks out plants |
| `S-F+` | A careful forager that flees danger |
| `M+` | Something that approaches mouths. With a spike, a hunter |
| `T+S-` | Chases swimmers, but not armed ones |

There can be up to four reactions. Their order matters, so even caution against greed is something evolution can adjust.

## 3. How reactions mutate

Body mutations stay as they are, with the eye added to the cells that can appear. The 20% of mutations that change behaviour are split in two: half for movement, turning and mutation rate as now, and half for reactions. One reaction mutation does one of these:

- adds a reaction
- removes one
- replaces one
- flips one between `+` and `-`

**A silent gene to begin with.** The first leaves carry `F+`, though they have no eye to use it. It costs nothing and does nothing until an eye appears. It means a first eye can be useful at once, in the same way that the first leaves would already wander if they had a tail.

## 4. Larger bodies live longer

This was the surprise of the trials. Seeing hunters earned about three times what they cost to run, and still died out. Their bodies are big, so saving up for one child took nearly a whole life.

In nature, larger animals live longer. So:

> **Life span = 2,500 steps × the square root of the number of cells in the body**

| Cells | Life span |
|---|---|
| 1 | 2,500 |
| 4 | 5,000 |
| 9 | 7,500 |

It favours no particular way of life. It only stops size itself from being a death sentence. Even without eyes, it gave larger bodies and more variety.

## 5. Seeing it happen

- Eyes appear in pink, and in the key under the dish.
- The live counts gain **Seeing**: how many can see and move.
- The **most common reactions** among them are shown too, such as `S-F+`.
- The Organism Viewer shows the whole code, including reactions. Saved histories will still open.

## 6. What the trials showed

Each row is four worlds of 90,000 to 100,000 steps, measured over the second half.

| Rules | Worlds that died out | Three ways of life present | Most common body | Average cells | 10 or more hunters alive |
|---|---|---|---|---|---|
| Today's rules | 0 of 4 | 87% of samples | 38% | 1.4 | 6% |
| Eyes, cheap to run | **1 of 4** | 69% | 30% | 2.5 | 13% |
| Longer lives, no eyes | 0 of 4 | 100% | 14% | 1.9 | 6% |
| **Eyes and longer lives (this design)** | **0 of 4** | **100%** | **16%** | **2.1** | **34%** |

**Fleeing looks to have evolved by itself.** In several separate worlds, the leading organisms with eyes had `S-F+` or `S-`: get away from spikes. Nobody put that there.

**Ideas I tried and left out**

- *Recognising its own kind:* no clear difference, so it is not worth the extra rule.
- *Shorter sight (6 squares):* safe, but few organisms bothered with eyes.
- *Slower digestion:* very stable, but almost no hunters.
- *Cheaper spikes:* no help to hunters.

**A caution:** four worlds is a small sample, and worlds differ a lot by luck. The full test in section 7 is what counts.

## 7. How we will know it worked

Ten worlds of 200,000 steps, looking at the second half of each:

1. **No world dies out**, and at least 8 of 10 keep three or more ways of life
2. **Seeing pays:** organisms with eyes that can move last in at least 6 of 10 worlds
3. **Hunters gain ground:** 10 or more alive in at least a quarter of samples, against about 6% now
4. **It is really the sight that matters.** I will run the same worlds with eyes that cost the same but are blind. Eyes should do clearly worse there. If not, they are only hitching a ride, and I will say so

## 8. Order of work

One commit for each, with tests:

1. Larger bodies live longer
2. The eye, and the reaction genes
3. Colour, live counts and the Organism Viewer
4. Tune, run the full test and show you the results

## 9. What could go wrong

- **Grazers that see too well can strip the dish.** In one trial, a seeing family cut the leaves from 847 to 94. The cost of an eye and longer lives seem to keep this in check. If not, shortening sight is the first thing to change.
- **Hunters may still be a minority.** They should be, as in nature, where there is always far more prey. But if they remain only visitors, the next thing to try is making meat worth more: cells leaving 5.9 energy rather than 4 also helped in a trial.
- **Speed.** Looking around takes time. The trials ran slower than today, though some of that is from larger bodies. I will measure it, and it must still draw at full speed.

## 10. Left for later

- **Dim light:** eyes that see less far in the dark, making the deep a place to hide
- **Hunger:** reacting differently when full or starving
- **Scent, and signals between organisms**
- **Fruit:** being eaten as a way to spread seeds. With eyes, a plant could gain from being *noticed*
- **The tree of life**, to see who descended from whom

---

## 11. What was built, and the results

Everything above was built. The first full test then showed a problem that the short trials had missed: one world of ten died out, and another was down to its last organism. These changes put that right.

- **Less food rains from above:** 3 pieces at a time, not 10. The free food kept grazers alive after they had stripped the plants, so the plants never got the chance to recover.
- **A mouth that touches a spike catches its prey.** Hunters had been swimming past their own kills. The shape of the body now matters more, like claws beside jaws.
- **A dead cell leaves 5.9 energy, not 4.** That is still less than any cell costs to grow.

Hunters needed both of the last two. In trials of five worlds, catching alone gave 10 or more hunters in 6% of samples, richer meat alone in 13%, and the two together in 54%.

Two smaller details: an organism that does not wander, but has an eye and a tail, **lies in wait** until it sees something. One that is cornered slips along the edge of the world.

**Results: 10 worlds of 200,000 steps, looking at the second half of each**

| Test | Target | Seeing worlds | Blind worlds, to compare |
|---|---|---|---|
| Worlds that died out | 0 | **0** | 0 |
| Keep three or more ways of life | 8 of 10 | **10 of 10** (nine in every sample, one in 74%) | 10 of 10 |
| 10 or more hunters alive | 25% of samples | **43%** | 51% |
| Organisms with an eye, on average | more than when blind | **10%** (4% to 25%) | 3% (2% to 4%) |

- **Sight is worth having.** Eyes that work are about four times as common as eyes that do not. Eight of the ten seeing worlds were above every blind one.
- **Fleeing evolved.** In six of the ten worlds, the leading organisms with eyes had `S-` first or close to it: get away from spikes.
- **Sight did not help the hunters.** They do as well in blind worlds. What helped them was catching their prey.
- **Sight seems to help the hunted.** In the four worlds with the most eyes, hunters were scarce: 10 or more in 1 to 13 samples of 50, against 23 to 44 in the other six. That is a pattern, not proof.
- **Bodies grew:** 2.6 cells on average, from 1.5, and the largest had 14.

**Not there yet**

- **Most hunters are still blind**, and live by touch. Chasing by sight has not become a common way of life.
- **There is no arms race that keeps going.** Bodies settle at around 2 to 3 cells.

---

## Two choices for Brendan

1. **Should the first leaves carry the silent `F+` gene?** I suggest yes. Without it, an eye and a useful reaction would both have to appear by luck. It is a small nudge, though, so the purist's answer is no.
2. **Is it all right for larger bodies to live longer?** I suggest yes. It made the biggest difference to variety, and it follows nature.
