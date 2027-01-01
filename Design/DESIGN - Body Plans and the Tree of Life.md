# Body Plans and the Tree of Life: a design for step three

**Status:** built and committed on 1 January 2027 (body plans in 1b0d0ec, and the tree of life in 2d92193 and a90d59a).

**Goal:** let bodies become truly complex, and let you see how they got there.

The rule stays the same: **we never write a creature into the program.** We only decide how bodies are built, and what it costs and gains to be large.

As before, I tried the ideas in a scratch copy first. Section 7 has the results, including the ones that did not work.

---

## Part one: body plans

Bodies have settled at 2 to 3 cells. I expected reusable parts to fix that. **On their own, they did not.** Small bodies kept winning, because nothing rewarded being large. So this design has four pieces, which work together.

### 1. Reusable parts

The genetic code can name up to three parts and use each one as often as it likes:

    M>1>1>E , TvS

The body comes first, and then part 1. Here part 1 is a tail with a spike under it, used twice:

    M T T E
      S S

- **One mutation in a part changes every copy of it.** Turn that spike into a mouth, and both change together. This is how nature builds legs, ribs and segments.
- **Making a part changes nothing at first.** A piece of the body is simply given a number. I checked this 4,413 times, and the body was the same every time. Evolution can then use it again with a single mutation.
- After a part is grown, the body carries on from where that part began, so parts hang off it like legs off a spine.
- Parts cannot contain other parts, for now. Bodies are still limited to 64 cells.

**Mutations:** 8% of mutations name a new part. A mutation that adds or swaps a cell can also put in a part. The rest stay as they are.

### 2. Growing up

Today a parent pays for a whole adult child in one go, which makes large bodies very slow to breed. Instead:

- A child is born with only **the first two cells of its code**, and the parent pays only for those.
- It grows the rest itself, one cell at a time and in the order of the code, when it can afford each one. This uses the same rule as healing.
- Only an organism with its whole body can have children.

So the order of the code starts to matter. A hunter that grows its mouth first can feed itself while it builds its claws. Childhood also becomes a dangerous time.

### 3. Too big to eat

> **A mouth or spike can only harm an organism up to twice its own size, counted in cells.**

This made the biggest difference of all. Growing becomes a way to be safe, and hunters must then grow to keep up. That is an arms race, and it is one of the main reasons for size in nature.

It is not the old force rule coming back. Being big does not kill anything, and it costs energy every step. Small organisms can still live beside giants, by being many and quick to breed.

### 4. A little more saving for size

Larger bodies already need less energy for each cell. This strengthens that: 10 cells cost 2.5 times as much to run as one, rather than 4 times.

---

## Part two: the tree of life

A new window, opened from the menu, that draws the history of the world as it happens.

    first leaf ==+=====================================  L
                 |
                 +-----+==============================   M
                       |
                       +----+=======================     M>T
                            |
                            +------------  (died out)
                            |
                            +=====================       M>1>1>E

- **Time runs from left to right.** Each line is a species: organisms with the same body. A branch is the moment a mutation made a new one.
- **Thickness** shows how many are alive.
- **Colour** shows how they live: green for plants, red for scavengers, orange for grazers, white for hunters.
- **Point at a line** to see its body in colour, its code and reactions, when it lived, and the most that were ever alive.
- **Click a line** to light up its whole ancestry, back to the first leaf.
- It keeps up while the world runs, including in Fast Forward.

**Keeping it readable.** Most mutations die out within a few births, and there are far too many to draw. Only species that reached 20 alive at once are shown, along with their ancestors. A slider changes that number.

**Keeping it light.** Each species needs only a small record, and those that came to nothing are forgotten. This matters, as an earlier version of the program kept every organism that ever lived in memory.

The Organism Viewer stays as it is.

---

## 5. Seeing it happen in the main window

- The live counts gain **Largest alive**, and **Average size of those that move**. The average of everything is swamped by single leaves, just as bacteria outnumber animals on Earth.
- The Organism Viewer shows the whole body, with its parts in the code.
- Saved histories still open.

## 6. What could go wrong

- **Eyes became less common** in the trials: about 4% of organisms, against 10% today and 3% for eyes that do not work. So sight may matter less in this world. I do not know why yet. It could be that young organisms have no eye at first. This is the first thing I would look into while building.
- **Giants can push a world to the edge.** One world of ten fell to 46 leaves at its lowest, and ended with only 221 organisms alive. It had also grown the largest body, at 46 cells.
- **Speed.** More cells means more work. The trials ran noticeably slower than today. I will measure it, and it must still draw at full speed.
- **Codes get long.** They stay readable, but the window will need to shorten them.

## 7. What the trials showed

**One piece at a time** (four worlds each, 100,000 steps, second half)

| Rules | Average size of those that move | Organisms with 6 or more cells | Hunters alive |
|---|---|---|---|
| Today | 4.1 | 0.8% | 15 |
| Parts, and more saving for size | 4.0 | 0.6% | 18 |
| ...and growing up | 3.6 | 1.4% | 34 |
| **...and too big to eat (this design)** | **5.4** | **6.0%** | **34** |
| Too big to eat, added to today's rules alone | 5.9 | 9.3% | 13 |
| This design without growing up | 6.6 | 31% | 22, and **one world of four nearly died out** |

So size comes from "too big to eat", while growing up brings the hunters and keeps worlds stable.

**The full test of this design** (10 worlds, 200,000 steps, second half)

| | Today | This design |
|---|---|---|
| Worlds that died out | 0 | **0** |
| Three or more ways of life | 97% of samples | **99.8%** |
| Hunters alive, on average | 9 | **27** |
| 10 or more hunters alive | 43% of samples | **96%** |
| Average cells, all organisms | 2.6 | **3.4** |
| Largest body | 14 | **46** |
| Organisms with an eye | **10%** | 4% |

At the end of those runs, about 4 in 10 organisms used the same part more than once. In one shorter trial, the leading hunter used four copies of a part made of mouths, spikes and an eye, joined by tails.

**Ideas I tried and left out**

- *Cells inside a solid body are safe:* plants became small blocks that nothing could eat, and grazers died out.
- *A tighter size limit (1.5 times):* stranger and larger creatures, but worlds often came close to collapse.
- *Being born with only one cell:* fewer hunters than with two.
- *Even longer lives for large bodies:* more hunters, but no more size.

## 8. How we will know it worked

Ten worlds of 200,000 steps, looking at the second half of each:

1. **No world dies out**, and at least 8 of 10 keep three or more ways of life
2. **Complexity:** at least 10% of organisms have 6 or more cells, against under 1% today
3. **Hunters last:** 10 or more alive in at least 75% of samples
4. **Parts earn their place.** I will run the same worlds without reusable parts. If bodies do just as well without them, I will say so
5. **Sight still pays:** eyes that work are clearly more common than blind ones. If not, I will look for the reason before calling it finished

For the tree: it must draw a 200,000 step world without slowing it noticeably, and its branches must match the real parents in a test.

## 9. Order of work

1. Too big to eat, and the saving for size
2. Growing up
3. Reusable parts
4. Counts in the main window, the full test and tuning
5. **Stop, for you to run it**
6. The tree of life window
7. **Stop, for you to run it**

**Nothing is committed until you have tried it and asked.** I will then make one commit for each piece.

## 10. Left for later

- **Mirrored parts,** for bodies with a left and a right side
- **Parts inside parts,** for limbs that have fingers
- **Hunger, dim light, scent and signals**
- **Fruit,** so that being eaten can spread seeds
- **Seasons, or a dish with different regions,** so that species can part ways

---

## Two choices for Brendan

1. **Is "too big to eat" all right with you?** I suggest yes, at twice its own size. It is the piece that makes large bodies worthwhile.
2. **Should I build the body plans first, and stop for you to try them before the tree?** I suggest yes. It lets you judge the new creatures early, and the tree will have far more to show.
