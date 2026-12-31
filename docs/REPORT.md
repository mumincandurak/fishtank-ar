# Screen as a Window to a Virtual World

CSE 462/562 Augmented Reality, Term Project, Fall 2026

Mümincan Durak, source code: https://github.com/mumincandurak/fishtank-ar

## 1. System overview

A 15.8-inch portable monitor lies flat on a table and acts as a window. A hand-held iPhone 13 is the eye of the viewer. The output is the phone's live video in which the monitor area is replaced by a virtual world, rendered for exactly the current camera position.

Two steps are done once: camera calibration (Section 3) and the window model (Section 4). Four steps run on every picture: marker detection and pose, eye position with filter, off-axis rendering, and compositing (Sections 5 to 8). The program is written in Unity 6 with OpenCV for Unity. The projection matrix, the homography, the Kalman filter and the layout optimisation are our own code; marker detection and PnP come from OpenCV.

![](figures/setup.jpg)

*Figure 1. The setup: laptop and monitor with four markers. The laptop shows the simulated camera of Section 10. The phone took this photo, so it is not visible.*

## 2. Coordinate frames

| Frame | Origin | Axes | Unit |
|---|---|---|---|
| C, camera | optical centre | x right, y down, z forward | mm |
| W, window | centre of the visible screen area | x right, y up, z out of the screen | mm |
| V, virtual world | same as W | same as W | mm |
| U, Unity | centre of the visible screen area | (x_W, y_W, −z_W) | mm |

Unity is left-handed, so z changes its sign between W and U. Points behind the screen have z_W < 0. The monitor lies flat, so "up" in the campus model is +z_W, towards the viewer. This does not change the mathematics, because everything is computed in W.

## 3. Camera calibration

Chessboard with 5 × 7 inner corners and 29 mm squares, 16 pictures at 1280 × 720:

- fx = 1638.79, fy = 1634.06, cx = 643.14, cy = 338.58 (pixels)
- k1 = −0.0701, k2 = 0.7812, p1 = 0.00085, p2 = 0.00044, k3 = −1.2433
- RMS reprojection error 0.287 px (target: below 0.5 px)

The horizontal field of view is about 43°, so the camera has to stay roughly 60 to 90 cm away to see all markers.

**The phone changes its crop.** The camera matrix is only valid for the picture it was calibrated with. The iPhone sometimes delivers a wider picture and changes between crops by itself. Two pictures from the same position differed by a pure scale of 0.894 about the centre (0.2 px residual); in a later recording the scale was 0.77 for more than a minute. With the wrong matrix the marker error rises to 3 to 12 px and the window jumps or disappears. The program therefore keeps one matrix per known crop and takes the one with which the markers fit clearly better in four successive pictures. Within one crop the best scale still varied by a few percent, which we attribute to autofocus.

## 4. Window model

The visible area measures about 350 × 197 mm with a ruler and 351.1 × 196.3 mm with the method below. The screen corners in W are therefore (±175.6, ±98.1, 0). Four ArUco markers (DICT_4X4_50, IDs 0 to 3, 40.5 mm) are glued above and below the screen.

Measuring marker centres with a ruler is accurate to about 1 mm, which is more than one pixel in the image. We therefore measure the layout with the camera itself. From pictures taken from different directions we estimate together: the camera pose of every picture, position, angle, height and tilt of every marker, and the screen size. The sum of squared reprojection errors of all marker and screen corners is minimised with Levenberg-Marquardt; Huber weights limit the influence of wrong corners. The ruler measurement of the screen width gives the scale.

The tilt turned out to be necessary. The cardboard is not flat: the markers lean by 4° to 12°. With a flat model the error stayed at 1.98 px; with tilts it fell to 0.80 px, and two halves of the pictures gave the same layout. The final layout comes from 12 pictures with an error of 0.48 px at the markers and 0.39 px at the screen corners. These are errors of the fit, not of new pictures; Section 10 gives those.

## 5. Marker detection and pose

Marker corners are refined to sub-pixel accuracy. The pose X_C = R·X_W + t is found with `solvePnP` from up to 16 corners. The distortion coefficients are passed to the solver, which has the same effect as undistorting the detected corners first.

A planar target allows two poses. IPPE returns both. We refine each with Levenberg-Marquardt, discard those with the eye behind the screen (e_z ≤ 0), and take the smaller reprojection error. If the errors are nearly equal, we take the pose closer to the previous eye.

If the error exceeds 0.8 px, the pose is solved again without each corner in turn. If leaving out one corner halves the error, that corner was wrong, for example because a finger covers it.

**What went wrong first.** With an 8 px refinement window the reprojection error on the real setup stayed near 3 px, although the simulation gave 0.3 px. Back-projecting the corners onto the table showed that only corners facing the monitor were wrong: the window reached the black bezel and pulled them 2 to 4 mm towards it. With a window of 0.3 marker cells the error of these corners in a photo of the setup fell from 4.4 to 0.2 px.

In the video the detector still joined marker and bezel sometimes and moved a side by 1.5 to 5 mm. Every side is now measured again from the inside of the marker outwards: the first dark-to-bright step is the marker edge, the bezel comes later. Lines are fitted to these points and intersected. On 120 synthetic views made from the setup photo the corner error fell from 1.01 to 0.18 px.

**Hidden markers.** When a marker disappeared, the eye jumped by about 10 mm, because small constant corner errors no longer averaged out. While all four markers are visible, the program learns these errors and subtracts them when a marker is missing, but only near the same viewpoint (fully within 10 mm, not at all beyond 40 mm).

## 6. Eye position and filter

The camera centre is the point with X_C = 0, so 0 = R·e + t and **e = −Rᵀ·t**.

The eye is smoothed with a constant-velocity Kalman filter with state (position, velocity):

p' = p + v·Δt, v' = v, with random acceleration as process noise.

The axes are treated as independent, so the 6-dimensional filter splits into three 2-dimensional ones. The assumed acceleration adapts: small while the prediction fits, large as soon as a measurement leaves its 3σ range. This calms a still camera without a long delay in fast movements. Measurements with fewer visible markers get a larger variance. Steps faster than 1.5 m/s are treated as errors; without this limit, a jump of 200 mm after the loss of two markers turned into a large velocity and the filter overshot by several hundred millimetres.

## 7. Off-axis projection

The screen lies in the plane z = 0 with edges at x = ±w/2 and y = ±h/2. The eye is at e, at distance e_z from this plane. The virtual camera looks along the screen normal and **never rotates**; only its frustum becomes asymmetric.

Seen from the eye, the left screen edge lies at −w/2 − e_x at depth e_z. By similar triangles its position on the near plane at distance n is scaled by n/e_z:

- l = (−w/2 − e_x)·n/e_z, r = (w/2 − e_x)·n/e_z
- b = (−h/2 − e_y)·n/e_z, t = (h/2 − e_y)·n/e_z

These limits give the matrix

```
[2n/(r-l)   0          (r+l)/(r-l)    0         ]
[0          2n/(t-b)   (t+b)/(t-b)    0         ]
[0          0         -(f+n)/(f-n)   -2fn/(f-n) ]
[0          0         -1              0         ]
```

If the eye is centred, l = −r and b = −t, and the matrix becomes an ordinary symmetric projection. The render target has the aspect ratio of the screen, so its four corners correspond to the four physical screen corners. The program checks this in every frame; the deviation is below 0.001 px.

Objects may stand in front of the screen (z_W > 0) as long as they stay inside the pyramid between eye and screen. Our butterfly flies out of the window and is kept inside this pyramid.

## 8. Compositing

The four screen corners are projected with the pose. A homography maps the camera image to the render texture. The shader treats every output pixel as follows: convert to normalised coordinates, remove the lens distortion, apply the homography, and read the texture if the result lies inside the screen. The order matters, because a homography is only valid without distortion. The screen edge is blended over one pixel. The pose always belongs to the displayed picture, so the window does not lag behind the video.

## 9. Virtual world

**Tunnel.** A wireframe tunnel whose front edges are the screen edges, cubes at 10 cm, 50 cm and 2 m, and a ground grid. It proves the geometry.

**Campus.** A miniature of the Gebze Technical University campus. Ground plan, roads and tracks come from OpenStreetMap; buildings were modelled from photos, and their heights are partly estimated. Trains, cars and people move. The wooden frame around the opening is a near reference that makes the parallax easy to see. Seen from above, the first version looked like a flat map. Heights are therefore exaggerated three times and the sun is low, so that long shadows show the volume; clouds and gulls form a layer between window and ground.

![](figures/tunnel.jpg)

*Figure 2. Tunnel test from three viewpoints. The yellow front edge lies on the screen edge; the 10 cm, 50 cm and 2 m cubes shift by different amounts.*

![](figures/campus.jpg)

*Figure 3. The campus from the front, from the left and from a strong angle on the right. The red text is the watermark of the OpenCV for Unity trial version.*

**True fish-tank mode.** The same render texture can cover the monitor itself, so the raw camera video already looks correct without compositing (Figure 4). The monitor is redrawn more often than the camera delivers pictures. Here the eye therefore moves on with the velocity of the Kalman filter between two pictures. In a simulated hand movement of 0.4 Hz this reduced the roughness of the motion (RMS second difference) from 9.2 to 2.3 mm. With compositing this is not done, because the eye must belong to the displayed picture.

![](figures/fishtank.jpg)

*Figure 4. True fish-tank mode: raw camera pictures of the monitor. The blue strip at the top is the menu bar of macOS.*

## 10. Evaluation

| Quantity | Result |
|---|---|
| Calibration RMS | 0.287 px |
| Marker reprojection error | 1.04 px |
| Screen corners, distance projected to detected | 1.00 px |
| Eye jitter, still camera, before filter (x, y, z) | 0.008 / 0.019 / 0.018 mm |
| Eye jitter, still camera, after filter (x, y, z) | 0.007 / 0.019 / 0.017 mm |
| Frame-to-frame step of the eye, before filter | 0.006 / 0.009 / 0.011 mm |
| Frame-to-frame step of the eye, after filter | 0.002 / 0.003 / 0.004 mm |
| Camera frame rate | 24 fps |
| Rendering frame rate | 175 fps |
| Tracking time per picture | 15.9 ms |
| Latency from light to program | 145 ms (median of 12, 123 to 157) |

Except for calibration and latency, all values come from one recording of 241 pictures with a fixed phone; a pose was found in every picture, although one marker was missing in 124 of them.

**Is the filter useful?** With a fixed camera the noise is already very small, and the filter hardly changes its spread. It reduces the steps between successive pictures, which are visible as trembling, to about a third. The jitter of a hand-held camera cannot be separated from the real movement of the hand and was not measured.

**Method.** Jitter is the standard deviation of the eye over 10 s with a fixed camera; the spread of frame-to-frame steps is given as well. For the corner error the screen edges are detected in the picture without using the markers' accuracy: the strongest brightness step across each edge at 48 points, a line fit per side, and the intersections of the lines. For the latency the computer screen changes from black to white and the time until the brightness in the camera picture passes the middle level is measured; the delay of the final display is not included.

**Simulation.** To test without hardware, a shader draws the desk through the calibrated camera model, so the true eye position is known. With a still camera the mean eye error was 0.4 mm. The simulation did not contain the bezel problem of Section 5, which shows its limits.

## 11. Limitations

- The phone delivered 24 instead of the required 30 pictures per second, although it offers a 30 fps mode. Tracking needs 15.9 ms per picture, so the program itself could follow 30 fps.
- Fast movements blur the markers, and near views cut them off. With one or two markers the window can visibly leave the screen edge for a moment. Such moments were cut from the video.
- An unknown crop of the phone would still make the window jump or disappear.
- In fish-tank mode the picture follows the camera with the full latency of at least 145 ms.
- The video arrives wirelessly. In the campus network the delay was clearly visible; it disappeared with the phone's own hotspot.
- The trial version of OpenCV for Unity draws a moving watermark that sometimes hides a marker. Two markers on one side of the screen give a much weaker pose than four.
- Autofocus could not be locked and changes K slightly.
- Real objects in front of the monitor are covered by the virtual image.

## References

1. C. Ware, K. Arthur, K. Booth, *Fish Tank Virtual Reality*, CHI 1993.
2. R. Hartley, A. Zisserman, *Multiple View Geometry in Computer Vision*, 2nd ed.
3. R. Kooima, *Generalized Perspective Projection*, 2008.
4. T. Collins, A. Bartoli, *Infinitesimal Plane-Based Pose Estimation*, IJCV 2014.
5. Map data © OpenStreetMap contributors, ODbL.
