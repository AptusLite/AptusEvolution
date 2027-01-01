# Aptus Evolution: Natural Look

**Status:** built, tried by Brendan, and committed on 1 January 2027 (42bb0da).
Its companion is [DESIGN - Regions](<DESIGN - Regions.md>).

## 1. The idea

The window should look like a place where things live. One rule keeps it honest: **everything you see must be true.** Light is drawn where it really falls, and every cell of a body can still be seen. Only the drawing changes, so evolution is not affected.

![The new window](<Design pictures/New window.png>)

## 2. Water and light

- Water is bright at the top and fades with depth, at the same rate as the light in the rules.
- Ledges cast real shadows, in the places where leaves get no light.
- Soft shafts of light are decoration. They would be faint, as they do not mean more light.

## 3. Rock

Smooth, rounded stone with a lighter top. The rules still use squares underneath, so creatures may seem to overlap its edge very slightly.

## 4. Creatures

![Creatures from one world](<Design pictures/Creatures.png>)

Cells join into one soft body, and each looks like what it does:

| Cell | Drawn as |
|---|---|
| Leaf | A leaf |
| Mouth | A round mouth with teeth |
| Tail | A tail that waves as it swims |
| Spike | A sharp spine pointing outwards |
| Shell | A ringed plate |
| Eye | An eye that looks the way the body faces |

Each species has its own skin colour, so relatives look alike. Food becomes soft brown scraps that settle on ledges and the sea floor.

## 5. Zooming in

![Zoomed in](<Design pictures/Zoomed in.png>)

In the whole world, each cell is only two or three dots wide, so this detail cannot be seen. We need:

- **Mouse wheel to zoom, drag to move,** and a button to see the whole world again.
- **Simple shapes from far away, and full detail close up.**
- **Click a creature to follow it,** with a card that shows its body, way of life and code. This would replace the Organism Viewer.
- **Smooth movement** between steps when zoomed in, instead of jumping from square to square.

## 6. The window

- Dark, calm colours, so that the world stands out. The light blue and the handwriting font go.
- The world fills most of the window.
- Along the bottom: Pause, Fast forward, New world, and the four ways of life.
- The food, mutation and size settings move to a Settings panel. The detailed counts move to a panel that can be opened.
- The Tree of Life uses the same colours and creature drawings.

## 7. Speed

- **From far away:** a rough test drew about 5,500 soft cells in 2 milliseconds a frame, so there is plenty of room.
- **Close up:** the mock-up took about a tenth of a second for 115 creatures, including saving the picture. That is too slow as it stands. I would draw each body once and reuse it, redrawing only when it changes. **This is the main risk, and I would test it first.**
- Water and rock are drawn once for each view, not every frame.

Nothing needs to be downloaded. It all uses what the program already has.

## 8. Order of work

1. Water, light and soft cells in the whole-world view.
2. Zoom and move, with detailed creatures. Test the speed here.
3. The new window, settings and creature card.
4. Smooth movement and waving tails.
5. The same look for the Tree of Life.

Each step leaves a working program for Brendan to try.

## 9. How we will judge it

- At least as many frames a second as now in the whole-world view, and at least 30 when zoomed in.
- The same seed gives exactly the same history as before.
- Every control that exists now can still be reached.
- Brendan enjoys looking at it.

---

## 10. As built

Built on 2027-01-01, tried by Brendan, and committed (42bb0da).

- **Light is better than planned.** The water shows the light that really reaches each square, including the shade of every leaf. So the shafts are true, and not decoration.
- **Speed: passed.** Each frame takes about 3 milliseconds to draw at any zoom. Drawing was the main risk.
- **History: passed.** Three seeds gave exactly the same worlds as before, for 15,000 steps each.
- **Fast forward can now be watched.** Before, the picture stood still.
- **The Organism Viewer stays**, as it opens and saves histories. It is under Settings, and opens by itself from the message when life dies out. Opening it no longer ends a running world.
- **Reset became New world**, which starts another straight away.
- **There is no rock yet.** That comes with regions.
