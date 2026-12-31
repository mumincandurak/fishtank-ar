# Screen as a Window to a Virtual World

CSE 462/562 term project (fish-tank AR). A fixed monitor becomes a window into a virtual miniature of the
Gebze Technical University campus. A hand-held calibrated phone plays the eye: four ArUco markers around the monitor
give its position, the virtual world is rendered for exactly that position with a hand-built off-axis projection, and
the result replaces the monitor in the live video.

Report: [`docs/REPORT.pdf`](docs/REPORT.pdf). The video is submitted separately.

## Pipeline

1. Camera frame, 1280x720, 30 fps requested, our iPhone delivers 24 (`WebcamFrameSource`)
2. ArUco detection, DICT_4X4_50, IDs 0-3, sub-pixel corners (`MarkerPoseSolver`)
3. Pose with `solvePnP` (IPPE, both solutions checked, then Levenberg-Marquardt). The lens distortion is part of the
   solver's camera model. Eye: `e = -R^T t` (`CameraPose`)
4. Constant-velocity Kalman filter on the eye (`EyeKalmanFilter`)
5. Off-axis projection for the eye and the physical screen rectangle, into a texture (`OffAxisCamera`)
6. Homography from the four projected screen corners, warp on the GPU with lens distortion (`Compositor`, `Composite.shader`)

## Requirements

- Unity **6000.7.0f1**, Built-in Render Pipeline (developed on macOS, Apple Silicon)
- **OpenCV for Unity 3.0.5** (Enox Software) from the Unity Asset Store. Its licence does not allow redistribution, so
  it is not in this repository: import it to `Assets/OpenCVForUnity` before opening the scenes.
  The trial version draws a moving watermark into the image; when it covers a marker, that marker is not found.
- A monitor, four printed 40 mm markers and a camera

## Setup

1. **Calibrate the camera.** Use the OpenCV for Unity example `ArUcoCameraCalibrationExample` (we used a chessboard with
   5x7 inner corners, 29 mm squares, 16 pictures, RMS 0.287 px) at 1280x720. Save the XML as
   `Assets/FishTank/Data/camera_parameters1280x720.xml`. Keep the same lens, zoom and resolution afterwards.
2. **Glue the markers** outside the screen corners, on one flat, rigid base: ID 0 top left, 1 top right, 2 bottom right,
   3 bottom left. Print at 100 % and leave a white margin around each marker.
3. **Enter the sizes** in `Assets/FishTank/ScreenConfig.asset` (millimetres, origin = centre of the visible screen area,
   x right, y up): visible width and height, marker side length, the four marker centres, quarter turns of rotated
   markers, and the height of the marker plane (negative = below the screen surface). Then tick *Measured*.
4. **Camera name:** object *Phone Camera* in `Main.unity`, field *Device Name*.

## Run

Open `Assets/FishTank/Scenes/Main.unity` and press Play. It starts with a **simulated camera**, which draws the desk and
the markers through the real calibration, so everything can be tried without hardware. **V** switches to the real camera.
On macOS start Unity from a terminal, otherwise it may not get the camera permission.

| Key | Action |
|---|---|
| V | real / simulated camera |
| M | campus / tunnel test scene |
| C | compositing on / off |
| K | Kalman filter on / off |
| J | 10 s measurement, written to `Recordings/` (hold the camera still for the jitter values) |
| L | measure the marker layout and the screen again: show a bright picture on the monitor and hold the camera still at 20 different places; the result is saved in `ScreenConfig`. Until this has succeeded once it also runs in the background |
| N | measure the latency: point the phone at the computer screen, which flashes for 30 s |
| O | turn the phone picture by 180 degrees (sudden turns by the phone are undone automatically; keep it in landscape) |
| P | call the butterfly |
| WASD or arrows, Q/E, R, T | simulated camera: move, closer/farther, reset, tour |
| H | short text / all values and keys / no text |

*True fish-tank mode (macOS):* menu *FishTank > Window on the Monitor* covers the second monitor with the picture (the same menu item closes it). Before Play it shows a red border that must be visible on all four sides. Set *System Settings > Menu Bar > Automatically hide and show the menu bar* to *Always*, otherwise the menu bar can cover the top of the picture. A second Game view is not enough: its toolbar would shift the picture.

Other scenes: `CampusWorld.unity` and `TunnelTest.unity` show the window alone with the keyboard as eye.
All scenes can be rebuilt with the menu *FishTank*. Tests: *Window > General > Test Runner*, EditMode.

## Coordinate frames (mm)

| Frame | Origin | Axes |
|---|---|---|
| C camera | optical centre | x right, y down, z forward |
| W window = V virtual world | centre of the visible screen | x right, y up, z out of the screen |
| U Unity | centre of the visible screen | (x_W, y_W, -z_W) |

## Credits

- Map data © OpenStreetMap contributors, [ODbL](https://www.openstreetmap.org/copyright). `tools/` holds the scripts that
  download and convert it.
- OpenCV for Unity by Enox Software (not included)
- The GTU logo belongs to Gebze Technical University.
