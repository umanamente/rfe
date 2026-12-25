---
section: Artwork, interface and licensing
date: 25 December
decision: How AI and one developer work on the mod
---
# AI + I

<!-- summary: How AI agents write code for this mod, and how plans, small modules and tests make it different from vibe coding. -->

> **From the maintainer**
>
> I am a senior software developer. Development has been my job for 15 years, and I started programming long before that. I began to study neural networks when the letters GPT meant nothing to anyone but a few initiates, and AI made people think only of *The Matrix*.
>
> Today I can say plainly that *The Matrix* no longer looks like science fiction. It is turning into alternate history. AI now knows more and can do more than any single developer. I cannot write 5,000 tests in an hour, or start the program 200 times after every change and check it by hand.
>
> On the one hand, this has opened the way into development for millions of people who got their experience of it in Minecraft. On the other hand, we developers with experience can now release products from our own sofa that are better than what Google and Microsoft release.
>
> In this article I tell honestly how I used AI. I also explain how vibe coding differs from development with AI.
>
> *This letter was written by a human.*
>
> — Umanamente

Two AI agents have worked on this mod, first Codex and now Claude. They read the code, propose changes, write them and run the tests. I decide what the mod should do and what goes into it.

An agent writes a hundred lines faster than I can read them. The lines compile, they look tidy, and the explanation that comes with them sounds sure of itself. None of that says whether a cow still walks into the right pen. So most of my effort goes into the things around the code: the plan before it, the shape it has to fit, and the tests it has to pass.

## The plan comes first

I ask for a plan before any code. A wrong idea is cheap to fix while it is still a paragraph.

The [archival storage unit](ten-thousand-idle-stacks.md) shows why. It visited 10,000 stored stacks on every tick, and one idea was to replace steel and other raw materials with lines in a ledger. That would have been fast, and it would have changed the format of every save. We settled the question before the work began: keep the save as it is, and come back to the ledger only if the measurements ask for it. They never did. An agent that started with the code could have built a very good ledger.

Decisions like this one are written down in [these articles](README.md). A new session with an agent remembers nothing of the last one. It can read here why a thing was done, and leave it alone.

> **Architecture decision record**
>
> What was decided, and why. ADR for short.

## Small parts with few connections

I want a change to stay in the place where it was made. If I change how a drone lands, the conveyors should not notice.

> **Loose coupling**
>
> When you touch one part of the program, you know that another part should not break.

The mod is divided into modules by what they do in the game: conveyors, ports, drones, slaughterhouses. Each keeps its code, artwork, translations and tests in one directory, and there are 107 of them. A module names the others it requires. The build stops if one of those is missing or if two modules require each other.

This helps me, and it helps the agent at least as much. It can read one module and its tests in full, where it could only skim the whole mod. A change to the drones that touches the conveyors is easy to notice in the list of files.

We also keep decisions apart from the game wherever we can. The [wagon planner](a-planner-without-a-map.md) gets a few positions and quantities and returns a destination. It has never seen a map, so a test can ask it a question without starting RimWorld. The [slaughterhouse](the-same-code-in-the-browser.md) went further. Its code runs on our website, in a browser, with a small stand-in for the game.

Order does not last by itself. An agent likes to add a helper that already exists two directories away. Putting the code back in order is therefore regular work here, and the tests tell us whether anything moved that should not have.

> **Refactoring**
>
> Changing how the code is built without changing what it does.

## The test is written before the code

If an agent writes the code first and the test second, the test tends to agree with whatever the code does. We turn the order round. The test says what should happen, it fails, and then the code is written.

> **Test-driven development**
>
> The test comes first and fails. Then you write the code that makes it pass. TDD for short.

When [a hungry colonist could not get a meal](the-meal-behind-the-wall.md) from a sealed store, the checks came before the repair. On the old code 79 passed and 11 failed. The 11 were the bug, described so exactly that there was little left to misunderstand. After the work 129 passed and none failed.

Old code needs a different kind of test. Much of this mod was written years ago by other people, and players rely on details that nobody wrote down. Before we change such code, we record what it does now. For the archive that meant 45 checks. Of these, 43 describe behaviour and pass on the old code as well: food rots at the same speed, and an egg hatches on the same tick. The agent was free to rewrite the inside of the archive, because the outside was held in place.

> **Characterization test**
>
> A test that records what old code does today, so that a change cannot alter it unnoticed.

Version 1.1.0 has 1,204 tests that run without the game, and GitHub runs them on every pull request. Another 42 scenarios start RimWorld itself, set up the machines and count what comes out. One rule for agents is written in [their instructions](../../../AGENTS.md): do not disable a test or raise a limit to make the checks pass.

## What the tests do not see

A green result can mean that the code is right. It can also mean that nobody looked.

Coverage finds the places where nobody looked. It counts the lines that ran during the tests. The tests without the game run only a small part of the mod’s code, and there is a reason for it. Most of a mod is conversation with the game: buildings, jobs, windows, drawing. That code runs only inside RimWorld. Our scenarios test it there, and the coverage tool cannot see them.

> **Code coverage**
>
> The share of the code that runs during the tests.

The result is more useful when it is divided by module. Conveyors and arms do better than most, because their decisions were taken out of the game. In production the tests without the game reach very little, so a change there leans on the scenarios, and on somebody playing. A high figure would not settle the matter either. A line can run without anyone checking its result.

Some mistakes can be found without running anything. Every build now checks the code against 72 rules of the .NET analyzers, and one remark stops it. We left out the rules that only concern style. While we were choosing them, the analyzers found a search box in the atomic reconstructor that turned the names of items into small letters and left the query as it was typed. A player who typed “Steel” with a capital letter got an empty list. No test had ever typed a capital letter there.

> **Static analysis**
>
> A program reads the code and looks for mistakes without running it. (Not AI. Just good old-fashioned scripts.)

## Vibe coding and development with AI

In vibe coding you describe what you want, start the program and look. If it seems right, you keep it. If it does not, you describe the problem and the agent tries again. The code itself stays out of sight. For a small tool that you will use twice this is a fine way to work, and it is how many people now write their first program.

It gets harder when the program has to live. The tenth change breaks the third, and nobody notices, because looking at the screen was the only check. Nobody can say why a part is built the way it is. The agent does not know either, so it guesses.

Both ways can use the same agent and even the same words. The difference is in what decides that the work is done. In vibe coding it is the impression that it works. Here it is a plan agreed before the code, a module with clear borders and tests that failed yesterday and pass today. A mod makes the difference easy to feel: a mistake reaches somebody’s colony with a hundred hours in it, and describing the problem once more does not bring the save back.

## The plus sign

None of these habits is new. Programmers planned, divided their code and wrote tests long before an agent could do any of it for them. They were often the first thing to go when time was short. With an agent the balance has changed. Writing a test costs minutes, and going without one costs more than it used to, because the code arrives faster than anyone can check it by eye.

The agents do most of the typing. What the mod should be, and when it is good enough for somebody’s colony, is still my part.
