# Mimic’s Day Out • The Kitchen Pantry

A tiny wooden thief, two wheels of cheese and a very inconvenient table.

## Art direction

- A cutaway storybook kitchen with chunky joinery and a brass-bound chest that waddles on little feet.
- Cool slate #142137 and painted blue #35546C frame walnut #784634 and maple #CF8950. Use cream #F7F4EB for text and mint #66E4DE for the player. Gold #FFD260 marks loot.
- Bright edges, a soft key light and quiet floor tiles keep the jumping surface and cheese easy to read.

## Play Level 1

Open the repository root in Unity **6000.3.24f1**. Double-click **Assets/Scenes/01_KitchenPantry.unity** and press Play. The Pantry is the first enabled build scene. The original SampleScene is still available separately.

| Input | Action |
| --- | --- |
| WASD / arrows | Move or turn while aiming |
| Space | Jump |
| E / left mouse | Eat a nearby cheese, or cancel aim |
| Hold Q / right mouse | Plant your feet and aim with the movement keys |
| Release Q / right mouse | Throw the last cheese you ate |
| R / Escape | Retry / pause |
| Enter on results | Play again |

Bring both cheeses to the brick chimney on the table. Three spinning coins award ten points each and never add weight. There are no enemies or time limits in this introductory room. A personal best time and highest score are saved independently.

<details>
<summary>Two ways to escape</summary>

- Approach the ramp from its left end and walk right with both cheeses.
- Stand on the lower floor about four metres in front of the table centre. Hold Q, face up and aim the dots onto the boards. Release, jump onto the table with one cheese and eat the other again. Spitting closes the chimney until both cheeses are back inside Chestnut.

</details>

## Design and testing

The 1.05 m tabletop sits between the one-cheese and two-cheese jump heights. The projected throw and moving cheese use the same swept sphere. Use the weight cue, the sound of landing and the visible lid angle to predict whether a hop will work.

Run the Pantry Play Mode tests in Unity Test Runner or from the repository root with Unity CLI:

~~~sh
unity test . --mode PlayMode --filter MimicsDayOut.Tests --output /tmp/pantry-results.xml -- -nographics
~~~
