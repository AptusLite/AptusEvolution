Aptus Evolution - An Evolution Simulation
Copyright(C) 2020 - Brendan Price

About Aptus Evolution

The Aptus evolution program shows a process of evolution via natural selection.

It is governed by the following rules, and these rules only: 
	# Light falls from the top of the world, and fades with depth. Leaves take it, and shade whatever is below them
	# Warm water rises from vents in the sea floor, and cools on the way up. Gills take its warmth, and leave less for whatever is above them
	# Nothing can pass through rock, and light and warmth stop at it. Each world has its own sea floor and ledges
	# Food is what the dead leave behind, and slowly sinks, until it lands on rock or other food. None falls from above unless you turn that on in Settings. Each item gives 4 energy points to the organism that eats it
	# Life begins as ten identical single leaves. Everything else has to evolve
	# Organisms grow from a genetic code, which places seven types of cell:
	## Leaf: makes energy from light
	## Gill: makes energy from warm water
	## Mouth: eats food, and bites leaves and gills. It must then digest before it can eat again
	## Tail: pushes the organism forwards, if there is clear water behind it
	## Spike: destroys the cells it touches, except shells. Two spikes destroy each other
	## A mouth that touches a spike of its own body catches what the spike destroys
	## Shell: cannot be harmed, but is heavy
	## Eye: sees what is nearby
	# The code can name a part and use it many times. M>1>1,TvS is a mouth with two copies of a tail and spike. When a part changes, usually only one copy does, and becomes a part of its own
	# Parts can also be grown on both sides of the body at once. 4, 5 and 6 are parts 1, 2 and 3 with their mirror images
	# Organisms face the way they swim. Heavy bodies are slower, and so are wide ones, as the water resists them
	# A push that is off centre is partly wasted, and turns the body as it swims
	# A child is born with the first two cells of its code, and grows the rest as it can afford them
	# The code also lists reactions, such as S-F+ : get away from spikes (S-), and if there are none, go to food (F+). They only matter to those that can see and move
	# Every cell costs energy to grow and to keep alive. Large bodies need a little less for each cell, and live longer
	# A fully grown organism replicates once it has enough energy to grow the first cells of a child, to give it some more to start with, and to live on itself. Then its child buds off and drifts a short way
	# How much extra a parent gives its young can evolve. With more, each child has a better start, but there are fewer of them
	# At first, 1 in 5 births has a mutation: one small change to the body, behaviour or reactions. This rate also evolves
	# Wounded organisms can heal. A parent and its child do not harm each other
	# Nothing can harm an organism more than twice its own size
	# Organisms die when they run out of energy or cells, or of old age. Their cells become food, holding any energy they had stored

Nothing in the program describes a plant, a ventling, a scavenger, a grazer or a hunter, tells anything to chase or flee, or favours heads or symmetry. The counts on screen only report where each organism gets its energy.

The water on screen is as bright as the light that really reaches it, so you can see the shade below the leaves. Likewise, it glows where it is really warm. Zoom with the mouse wheel, and drag to move. Click an organism to follow it.

To see far into the future, press Jump ahead. Nothing is drawn on the way, and at the end you can see what has changed.

To see how they came to be, open Tree of Life. Each line is a species, and each branch is the mutation that began it. Click a line to light up its ancestors, back to the first leaf.

Those are the rules, everything is governed by them. Their numbers are in AptusEvolution/World/Rules.cs and App.config, if you would like to experiment.

Please See video of Aptus Evolution:
https://youtu.be/2Yu4BVcjoro

For Developers:
 - To build and run in VS Code (Windows only):
    1. Install the .NET 10 SDK (https://dotnet.microsoft.com/download/dotnet/10.0) and Microsoft's C# extension for VS Code
    2. Open this folder (the one containing README.txt) in VS Code
    3. Press F5 to build and run
 - AptusEvolution proj contains the source code
 
 Other
  - AptusEvolutionInstallationFiles contains the Windows Installer file to install the program to your PC.
