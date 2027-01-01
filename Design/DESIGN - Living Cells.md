# Living Cells: a design for step one

**Status:** built on 2027-01-01, with both suggestions at the end accepted. Sections 1 to 11 are the design as approved. **Section 12 says what changed during tuning, and how it turned out.** The numbers in use are in `World/Rules.cs` and `App.config`.

**Goal:** let plants, grazers and hunters appear by natural selection, starting from one simple cell.

The rule for the whole design: **we never write a "predator" or a "plant" into the program.** We only decide what each cell can do and what it costs. Any way of life has to evolve.

All numbers here are starting points. I worked them out on paper, and expect to change them once we test.

---

## 1. The genetic code

It is still a short line of text that says how to grow an organism. The letter `c` becomes one of five cell types.

| Letter | Cell | What it does |
|---|---|---|
| `L` | Leaf | Makes energy from light |
| `M` | Mouth | Eats food, and bites leaves |
| `T` | Tail | Moves the organism |
| `S` | Spike | Destroys cells it touches |
| `H` | Shell | Cannot be harmed |

The arrows work as they do now. An example:

    M>T<<S | RANDOM | 120 | 10

- `M>T<<S` is the body: a mouth, a tail to its right, then two steps back left and a spike. On screen: **S M T**
- `RANDOM` is how it moves, with the same choices as today
- `120` is how many steps it takes before turning
- `10` is the chance of a mutation at each birth, in percent

**New: several arrows in a row.** Growth can step back over cells already built, so bodies can branch. Today a body can only be one long path. A cell that would not touch the body is not grown.

**Speed leaves the code.** It now comes from the body itself (section 3).

## 2. Gentle mutations

Today, one mutation can double, cut and flip the body together. Instead, each mutation makes **one** change:

| Change | Share of mutations |
|---|---|
| Swap one cell for another type | 30% |
| Change movement, turning or mutation rate | 20% |
| Change one arrow | 15% |
| Add one cell | 15% |
| Remove one cell | 15% |
| Duplicate a section | 4% |
| Mirror the body | 1% |

Most children of a good design are then nearly as good, which gives evolution a ladder to climb. The rare duplication still allows a big leap.

The mutation rate starts at 10% of births and can itself evolve, between 1% and 30%. Bodies are limited to 64 cells.

## 3. What each cell costs

| Cell | Energy to grow | Energy per step | Weight |
|---|---|---|---|
| Leaf | 6 | 0.001 | 1 |
| Mouth | 8 | 0.001 | 1 |
| Tail | 8 | 0.002 | 1 |
| Spike | 12 | 0.001 | 1 |
| Shell | 8 | 0.0005 | 3 |

- **Speed** is 2 × tails ÷ total weight, up to 2 squares a step. No tail means no movement, and shells slow you down.
- **Birth** happens when an organism has twice the energy its body cost. It pays to grow the child, then they share what is left.
- **Seeds:** a child starts up to 12 squares away, so plants can spread.
- **Old age:** life ends after 10,000 steps (just under 3 minutes at normal speed), so new designs get their chance.
- **Energy is never made from nothing.** Today a starved organism still turns into 6 energy of food per cell. From now on only light and falling food add energy, and a dead cell leaves 4, less than any cell costs to grow.

## 4. Light

Light falls from the top of the dish. This gives the dish *places*: a bright surface and a dark floor.

- Each column of the dish receives 0.01 energy per step.
- Light halves every 50 rows, so the floor is dark.
- A leaf takes half the light reaching it. Leaves below it get what remains.

| Leaf, with nothing above it | Energy gained per step | Can it live there? |
|---|---|---|
| At the surface | 0.0050 | Yes, easily |
| A quarter of the way down | 0.0025 | Yes |
| Halfway down | 0.0013 | Only just |
| Three quarters down | 0.0006 | No, it costs 0.0010 |

**Shade keeps plants in check.** Even at the surface, only about three leaves can live in one column, so the dish can feed about 1,800 leaves at most.

Falling food drops from 50 to 10 pieces every 100 steps, each worth 4. Light becomes the main source of life, and scavenging a side living. The sliders still work.

## 5. Meeting other organisms

This replaces "cells × speed decides who dies". Cells now meet cell by cell, when they are in the same square or side by side:

| | Leaf | Mouth | Tail | Spike | Shell |
|---|---|---|---|---|---|
| **Mouth touches** | Eats it | – | – | – | – |
| **Spike touches** | Destroys it | Destroys it | Destroys it | Both destroyed | – |

- A destroyed cell becomes food worth 4. To profit from killing, a hunter needs a mouth as well as a spike.
- An organism can lose cells and live on. Its children still grow the whole body.
- A mouth needs 300 steps (5 seconds) to digest each meal. Without this, grazers would strip the dish and then starve.
- A parent and its own child do not harm each other.

So **where** a cell sits matters: a spike beside a leaf protects it from grazers, like a cactus.

## 6. Does it add up?

Time to raise one child, under good conditions:

| Body | Way of life | Steps per child |
|---|---|---|
| `L` | Plant at the surface | about 2,250 |
| `M>T` | Grazer, with plenty of leaves | about 2,300 |
| `S>M>T` | Hunter, with plenty of prey | about 4,500 |

All three can raise a child within a 10,000 step life. The hunter only just manages two, so it is the one most likely to need help.

There is also a path of small steps from one to the next, and each step could pay its own way:

`L` → `L>M` (a plant that also eats) → `M>T` (a grazer) → `S>M>T` (a hunter)

## 7. Seeing it happen

- **A colour for each cell:** leaf green, mouth orange, tail blue, spike white, shell grey. Food stays red.
- **Ways of life:** a live count of plants, scavengers, grazers and hunters, judged by **where each organism really gets its energy**, not by its shape.
- **Species:** how many different bodies are alive, and the most common one.
- **Organism Viewer:** works as now, in colour. Old saved histories will still open, with `c` shown as a plain cell.

## 8. How we will know it worked

First, each run will be made **repeatable**: the same seed number gives the same history. Without that, we could not tell a better rule from a lucky run.

Then I will do 10 runs of 200,000 steps, and call it a success if:

1. At least 6 of the 10 still have three or more ways of life in their second half
2. No single body makes up more than 70% of the living in those runs
3. Different seeds lead to different worlds

## 9. Order of work

One commit for each, with tests:

1. Make runs repeatable
2. The new genetic code, gentle mutations and cell costs
3. Light, and cells meeting cells
4. Colours and the live counts
5. Tune the numbers, and show you the results

## 10. What could go wrong

- **One type may take over**, most likely plants. That is what stage 5 is for.
- **Grazers may boom and crash.** Some of that is natural. If they die out every time, I would slow their digestion or give plants safe places.
- **Speed.** There may be far more cells alive than today, and the display sends each one to the screen separately. I expect to need to draw them in one go.
- **The old rules go.** The README's rules and the force idea would be replaced. The original stays safe on `master`.

## 11. Left for later

Eyes, behaviour genes, scent, body-plan genes, sex and the tree of life. Also fruit: a cell that carries a seed, so that being eaten spreads the young of the plant, and both sides gain. They come next, once there is something worth chasing.

---

## 12. What was built, and the results

The numbers first worked out on paper did not work: single leaves took over, making up about 90% of all life, and there were no hunters. These changes fixed most of that.

**New rules**

- **Food sinks**, one row every 6 steps. This made the biggest difference: life at the surface now feeds life below, like "marine snow" in the sea.
- **Bodies hold their energy.** A dead or bitten cell gives 4, plus its share of whatever its owner had stored. Well-fed prey is worth more.
- **Larger bodies need less energy for each cell**, as in nature.
- **Wounds heal**, at the usual cost of growing each cell.

**New numbers**

| | Design | Now |
|---|---|---|
| Light for each column, per step | 0.01 | 0.05 |
| Energy per step: leaf, mouth, tail, spike, shell | 0.001, 0.001, 0.002, 0.001, 0.0005 | 0.006, 0.004, 0.008, 0.004, 0.0025 |
| Cost to grow a spike | 12 | 8 |
| Digestion | 300 steps a meal | 10 steps for each unit of energy |
| Old age | 10,000 steps | 2,500 steps |
| Mutation rate at the start | 10% | 20% |
| Food lasts | 60 | 20 (about 1,200 steps, long enough to reach the floor) |

**Results: 10 worlds of 200,000 steps, looking at the second half of each**

A way of life counted only if it had at least 10 members, made up at least 1% of the living, and their parents lived the same way.

| Test | Target | Result |
|---|---|---|
| Three or more ways of life | 6 worlds of 10 | 10 of 10, in 82% to 100% of samples |
| Share held by the most common body | under 70% | 13% to 35% on average |
| Different seeds, different worlds | yes | yes: 337 to 1,666 alive at the end, with different leading bodies |

**Not there yet**

- **Hunters are rare**, 2 to 5 alive at a time on average. They keep evolving, but do not found lasting families. They cannot see their prey, so they only meet it by luck.
- **Bodies are still small**, 1 to 2 cells on average. The largest in these worlds had 13.

Both point to the same next step: eyes, and genes for how to react to what is seen.

---

## Two choices for Brendan

1. **How should life begin?** I suggest ten identical single leaves, so that everything else has to evolve. Starting with a few grazers too would be quicker to get going, but less of a story.
2. **Is it all right to replace the force rule?** I suggest yes. Force makes size and speed the answer to everything, which is what holds diversity back.
