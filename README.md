# SpaceTraffic

A 2D simulation of cargo transport between space bodies (stars, planets, moons, asteroids), written in C# with [Avalonia UI](https://avaloniaui.net/).
Created as a semester project for the course KIV/UPG (University of West Bohemia, 2026/2027).

Bodies orbit their parents, produce cargo units into their warehouses, and transport ships carry the cargo between them according to the destinations and loading strategies defined in a scenario file.

Total time spend: `60 hours`

## Features

- Top-down map of the whole system with orbits, bodies and moving ships
- Ships fly to the point where the target body *will be* when they arrive (no chasing), with their trajectory and ETA shown
- Ship shapes and colours differ by speed and capacity
- Click a ship or a body to see its details:
  - a cargo chart over time (absolute units or % of capacity)
  - produced and received units
  - buttons to change key parameters (speed, capacity, transfer speed, strategy, warehouse, production)
- Heat map of cargo waiting on the bodies, with a legend
- Time controls: slowest, slower, pause, faster, fastest
- Zoom, pan and follow the selected object
- "Clear mode" that hides labels

## Requirements

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- Windows, Linux or macOS

NuGet packages (Avalonia 12, LiveChartsCore) are restored automatically during the build.

## Build

```bash
./Build.sh        # Linux / macOS
Build.cmd         # Windows
```

The build compiles the solution in Release mode and copies the output to `bin/`.

## Run

```bash
./Run.sh            # Linux / macOS, loads the "default" scenario
./Run.sh helios     # loads data/helios
Run.cmd helios      # Windows
```

Scenarios are loaded from `data/` (when started from the project root) or `../data/` (when started from `src/`).

You can also skip the build scripts during development:

```bash
cd src
dotnet run -- solar
```

If the scenario does not exist or contains an error, the application shows the error message instead of the map.

## Controls

| Input | Action |
| --- | --- |
| Left click on a ship / body | Select it and open its info panel |
| Right mouse drag | Pan the map |
| Mouse wheel, `+` / `-` | Zoom in / out |
| `R` | Reset zoom and position |
| `F` | Follow the selected object |
| `Space` | Pause / resume time |
| `M` | Toggle the heat map |
| `C` | Toggle clear mode (no labels) |

Time speed, zoom, follow, the chart type and object parameters can also be changed with the on-screen buttons.

## Scenarios

Scenario files are in `data/`: `default`, `solar`, `helios`, `helios_large`, `eldoria`, `eldoriaComplex`, `complex`, `test` and `eldoriaTest`.

Each file is plain text with three sections. Lines starting with `#` are comments.

```text
[BODIES]
# name   type    size  parent  orbit_radius  initial_angle  angular_speed  warehouse  prod_min  prod_max
Sun      star    1.50  -       0.00          0              0.000000       0          0         0
Earth    planet  1.00  Sun     3.00          20             0.986301       500        5         15

[DESTINATIONS]
# source  destination  probability
Earth     Mars         70

[SHIPS]
# name    speed  start  capacity  transfer_speed  strategy  max_loadtime
Falcon    0.4    Earth  20        10              FULL      0
```

- Angles are in degrees, counter-clockwise from the positive X axis. `angular_speed` is in degrees per simulation day.
- One simulation day is one second of real time at normal speed.

## Project structure

| Path | Contents |
| --- | --- |
| `src/` | Source code (`SpaceTraffic.sln`, `SpaceTraffic.csproj`) |
| `src/MainView.axaml.cs` | Rendering, input handling and the simulation loop |
| `src/Data.cs` | Scenario parser |
| `src/AstroBody.cs`, `src/SpaceShip.cs` | Simulation of bodies and ships |
| `src/Destinations.cs` | Destination probabilities |
| `src/ObjectWindow.cs` | Info panel and chart of the selected object |
| `src/HeatMap.cs`, `src/Shapes.cs` | Heat map and vector shapes |
| `data/` | Scenario files |
| `doc/` | Documentation (Czech) |
| `bin/` | Build output |

## License

MIT, see [LICENSE](LICENSE).
