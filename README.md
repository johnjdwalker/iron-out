# Iron Out

A single-player VR workshop game for Quest. Build shields, hammers, guns, blades and powered suits by hand, then try them on the practice dummy.

## Playing

You are a gorilla with no legs. Push off the floor and walls with your hands to move.

| Do this | With |
| --- | --- |
| Pick things up | Grip |
| Shoot, weld, wire, spray | Trigger |
| Reload | A / X while holding a gun |
| Gun flashlight | B / Y |
| Turn | Right stick |
| Call back a thrown shield, hammer or axe | Empty hand: hold grip + trigger |
| Suit, right hand beam | Right grip + A |
| Suit, left hand beam | Left grip + X |
| Suit, chest beam | Both grips + A |

The board by the platform tells you each step: take the part from the shelf, heat it in the forge, hammer it on the anvil, put it on the blue hologram, weld, wire, then press POWER UP. Blades get sharpened on the grinder.

## Opening it

Unity 6000.7.1f1 with Android support. Open `Assets/Scenes/Workshop.unity`.

- **Iron Out > Build everything** makes the part prefabs, the player and the workshop scene again.
- `play.sh` plays the game without a headset and checks it. `./play.sh gun,suit` runs only those checks.
- All models come from the Python files in `BlenderSource`, run with Blender 5.3.

## Credits

Movement is [GorillaLocomotion](https://github.com/Another-Axiom/GorillaLocomotion) by Another Axiom, under the MIT license in `Assets/ThirdParty/GorillaLocomotion`.
