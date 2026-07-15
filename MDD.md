# Highway Havoc – Master Design Document
Version: 1.3 (consolidated)

Amendment history:
- v1.1 — original document.
- v1.2 — added Vehicle Asset Guidelines, Garage Presentation, Configurable
  Game Variables.
- v1.3 — vehicle statistics confirmed as VISUAL ONLY; all 16 vehicles share
  identical gameplay (supersedes the Feature 007 spec's gameplay modifiers).

======================================================
PROJECT OVERVIEW
======================================================
Highway Havoc is a beginner-friendly low-poly 3D endless driving game for
Windows PC. Primary goal: a polished, fun, complete game while learning Unity
and C#. Avoid unnecessary complexity. Every system modular, easy to understand,
easy to extend. Smooth gameplay over excessive features.

======================================================
PLATFORM
======================================================
Platform: Windows PC. Engine: Unity (2022.3 LTS or newer). Language: C#.
Controls: Left Arrow = Move Left, Right Arrow = Move Right, Escape = Pause Menu.

======================================================
GRAPHICS
======================================================
Art style: low poly 3D, bright colors, clean environment, stylized assets,
minimal visual clutter.
Camera: fixed isometric, smooth follow, never rotates.

======================================================
GAMEPLAY
======================================================
Endless driving on a straight highway. Objectives: survive as long as
possible, collect coins, avoid obstacles, unlock new vehicles, complete
missions. Score is based entirely on DISTANCE TRAVELED.

======================================================
HIGHWAY
======================================================
Infinite straight highway. Three lanes. Generic environment. Roadside
decoration: trees, grass, guard rails, road signs, mountains, skybox.
Environment loops seamlessly.

======================================================
PLAYER
======================================================
Starter car: Volkswagen New Beetle. All vehicles share identical speed,
handling, and physics. Only appearance changes.

======================================================
CAR GARAGE — 16 vehicles
======================================================
Starter: 1. Volkswagen New Beetle.
Unlockable: 2. Suzuki Zen Estilo, 3. Audi TT, 4. Tesla Model Y,
5. Ford Mustang GT, 6. Nissan GT-R, 7. Toyota Supra MK5,
8. Mercedes S-Class, 9. BMW M8, 10. Chevrolet Corvette C7, 11. Porsche 911,
12. Ferrari F8 Tributo, 13. Lamborghini Huracan, 14. McLaren Senna,
15. Bugatti Veyron, 16. Subaru Impreza Sedan.
Cars are purchased using collected coins.

======================================================
OBSTACLES
======================================================
Traffic cars, traffic trucks, traffic cones, potholes. All traffic moves in
the same direction as the player.

======================================================
POWER UPS
======================================================
Shield — protects from one collision. Magnet — attracts nearby coins.

======================================================
LIVES
======================================================
Player starts with 3 lives. Collision removes one life. After all lives are
lost: Game Over.

======================================================
DIFFICULTY
======================================================
Difficulty gradually increases over time. Primary mechanic: increase player
forward speed continuously (like the Chrome Dino game). Secondary: traffic
density may increase slightly. The increase should feel smooth and natural.

======================================================
COINS
======================================================
Coins appear randomly. Collecting increases currency. Spent in the Garage.

======================================================
MISSIONS (examples)
======================================================
Drive 1/5/10 km. Collect 50/250/1000 coins. Avoid 100/500 vehicles. Purchase
first car. Unlock five cars. Unlock every car. Complete 10 runs. Survive 5 min.

======================================================
MAIN MENU
======================================================
Play, Garage, Missions, High Scores, Settings, Credits, Quit.

======================================================
GARAGE
======================================================
Display every vehicle. Locked vehicles display cost. Owned vehicles can be
selected. Only one selected vehicle.

======================================================
SETTINGS
======================================================
Master Volume, Music Volume, SFX Volume, Fullscreen, Windowed.

======================================================
AUDIO
======================================================
Engine loop, coin pickup, crash, button click, background music, game over.

======================================================
SAVE SYSTEM
======================================================
Save: high score, coins, unlocked cars, selected car, mission progress,
settings.

======================================================
UI STYLE
======================================================
Minimal, modern, rounded buttons, simple icons, clean typography.

======================================================
PROGRAMMING STYLE
======================================================
Modular systems. Separate gameplay systems into their own scripts. Avoid
duplicated logic. Reusable code. Comments for important systems. Readable
over clever.

======================================================
PROJECT PHILOSOPHY
======================================================
Complete one feature before starting another. Do not rewrite working systems
unless necessary. Prefer polished gameplay over more mechanics. When multiple
solutions exist, choose the simplest maintainable one. Learning + portfolio
project.

======================================================
VEHICLE ASSET GUIDELINES (v1.2)
======================================================
All vehicles are stylized low-poly models clearly inspired by their real-world
counterparts: preserve silhouette, proportions, recognizable design language
while remaining simple low-poly. Players should immediately recognize each
vehicle. Do NOT include manufacturer logos, badges, brand decals, copyrighted
textures, or real license plates. The vehicle system separates gameplay data
from art assets so models can be replaced without changing gameplay code.

======================================================
GARAGE PRESENTATION (v1.2, clarified v1.3)
======================================================
The Garage should feel rewarding even though every vehicle plays identically.
Each vehicle displays: name, unlock cost, ownership status, and COSMETIC
statistics (Speed, Acceleration, Handling) plus a short description.

**v1.3 — binding rule:** these statistics are visual presentation ONLY. They
must NEVER influence gameplay. Every vehicle has exactly the same maximum
speed, acceleration, lane change speed, physics, collision, and difficulty.
VehicleData continues storing the stat fields for Garage display. Players
choose cars aesthetically, not for performance.

Example descriptions: VW New Beetle — "The timeless icon that started your
journey." Ford Mustang GT — "American muscle with unmistakable attitude."
Ferrari F8 Tributo — "Italian engineering built for speed."

======================================================
CONFIGURABLE GAME VARIABLES (v1.2)
======================================================
Whenever practical, gameplay values are configurable through the Unity
Inspector or dedicated data assets instead of hardcoded: player speeds, speed
increase rate, lane width, camera values, coin value, vehicle prices, spawn
rates, mission rewards, audio volumes. Favor editable variables over
hardcoded constants.
