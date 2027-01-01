# Aptus Evolution: Regions

**Status:** built in a simpler form, tried by Brendan, and committed on 1 January 2027 (953d683). Section 6 has the results, which are not what section 3 suggested.
Its companion is [DESIGN - Natural Look](<DESIGN - Natural Look.md>).

## 1. The idea

Today the world is one open box of water. A successful grazer can reach almost everything, and every creature faces the same problem. Life on Earth had shallows, cliffs, ledges and deep sea floor, and each asked for something different.

We would add **one new thing: rock**, which follows two rules:

1. **Nothing can pass through it.** To a creature, it is the same as the edge of the world. Food lands on it.
2. **Light stops at it.** Below the first rock in a column, it is dark.

Nothing says who should live where. Regions come from the shape of the rock:

| Place | What makes it different |
|---|---|
| Sunlit shallows | Plenty of light, and crowded |
| Ledges | Catch sinking food in lighter water |
| Under a ledge | Dark, and sheltered from falling food |
| Basins, between ridges | Partly cut off, so each can go its own way |
| Sea floor | Dark, with food settling in the hollows |

## 2. Shape of the world

- An uneven sea floor, two tall ridges and up to sixteen ledges. Ridges stop just below the surface, so life can still cross.
- It is made from the world's seed, so every new world is different, and the same seed gives the same world.
- Starting life stays as simple as now: ten single leaves, placed in sunlit water.

## 3. What I found

Six worlds of each kind for 100,000 steps, looking at the second half:

| | Open water (today) | Floor and ridges | **Floor, ridges and ledges** | Floor, ledges and walls up to the surface |
|---|---|---|---|---|
| Organisms alive, on average | 1,447 | 1,412 | **1,942** | 1,930 |
| Fewest plants in any world | 39 | 5 | **451** | 535 |
| Hunters alive, on average | 98 | 108 | **153** | 159 |
| Species with 10 or more alive | 33 | 31 | **47** | 48 |
| Swimmers alive, on average | 141 | 112 | **68** | 62 |
| Average cells in a swimmer | 8.4 | 8.0 | **6.2** | 5.0 |
| Kinds of cell in a swimmer | 3.4 | 3.1 | **3.1** | 3.1 |

- **Worlds are much steadier with ledges.** This is what we hoped for after keeping mirrored parts.
- **More common species live side by side**, and there are more hunters.
- **Ridges alone do not help.** One of those worlds nearly lost its plants.
- **There are fewer swimmers, and they are smaller and no more complex.** This is the main concern. I have not tested why. One possibility is that more food stays near the top, so less is gained by travelling.
- **I cannot yet say that groups evolve apart.** Species stay slightly more within one third of the world (97% against 92%), but they mostly did already.

Six worlds is a small number, so these need the full test.

## 4. What to build

1. The rock, made from the seed, and the two rules above.
2. Creatures that meet rock turn, as they do at the edge. Seeds cannot land on the far side of rock.
3. Eyes see through rock at first. Blocking sight is a possible later step, as it would make hiding places.
4. A setting to choose open water, so old worlds can still be run.

Before building, I would try fewer or smaller ledges, to see whether we can keep the steadiness without losing swimmers.

## 5. How we will judge it

Ten worlds of 200,000 steps, against the same worlds in open water:

- No world dies out, and plants never fall below 100.
- At least as many common species and hunters as in open water.
- **Swimmers hold up:** at least three quarters as many as in open water, with as many kinds of cell.
- Nothing is ever inside rock, and the program still runs at full speed.

If swimmers do not hold up, I will say so, and we can decide which matters more.

---

## 6. As built, and results

**Ridges were left out.** In a trial of eight shapes, six worlds each, full ridges cut swimmers from 158 to 83, and nothing showed that they kept groups apart. What was built is an uneven sea floor and a ledge for every 100 columns. It can be turned off in Settings.

Ten fresh worlds of each kind, 200,000 steps, looking at the second half:

| | Open water | With rock |
|---|---|---|
| Worlds that died out | 0 | **1** |
| Worlds where plants fell below 100 | 1 | 1, and the one that died |
| Swimmers, on average | 176 | 163 |
| Kinds of cell in a swimmer | 3.8 | 3.7 |
| Hunters, on average | 155 | 160 |
| Common species | 36 | 35 |

Averages with rock are of the nine worlds that lived.

- **Steadier worlds: not passed.** The steadiness in section 3 was mostly luck in a small trial.
- **Swimmers hold up: passed.**
- **Common species and hunters: about the same.**
- **Nothing in rock: passed.** 3 million cells were checked.
- **Speed: passed.** Open water still has exactly the same history as before.

**Why a world died:** a fast swimmer with four mouths spread until it had eaten nearly every leaf, and then everything starved. Open worlds come close to this too. A leaf has nowhere to hide from a small, fast mouth.
