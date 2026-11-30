# Chicago Time Machine

An interactive augmented reality (AR) application that allows users to explore how the University of Illinois Chicago campus has changed over time.

**Course:** CS 428 – University of Illinois Chicago  
**Team:** Rishi Shah and Antonio Angeles Franco  
**Platform:** iOS  
**Status:** In Development

## Project Overview

Chicago Time Machine is an augmented reality application for iPhone that allows users to experience the history of the UIC campus through interactive 3D models.

The objective of this project is to make campus history more accessible and engaging. Instead of only viewing historical photographs, users can interact with a 3D representation of the campus, compare different time periods, and explore historical locations at life size.

The application currently focuses on the UIC Quad, allowing users to switch between the Great Court of the 1960s and the present day campus.

## Key Features

- **Tabletop Model:** Place a 3D model of the Quad on a detected surface. Users can move, resize, and rotate the model using touch gestures.
- **Switch Eras:** Switch between the 1960s Great Court and the present day UIC Quad using animated transitions.
- **Show Changes:** Highlight removed structures in red and newly added structures in green.
- **Step Inside:** Expand the model to life size, allowing users to explore the campus from a first-person perspective.
- **Information Markers:** Select buildings to view historical information and photographs.
- **Mini-Map:** View the user's current position and direction while exploring the life-size model.
- **Photographer's Spot:** Guide users to the original location and viewing angle of a historical photograph before displaying it over the model.
- **Realistic AR Placement:** Use surface detection, realistic shadows, and people occlusion to blend virtual objects with the real environment.

## Project Screenshots

The following screenshots were captured using Unity XR Simulation.

### 1960s Great Court

![1960s Great Court](screenshots/great-court-1960s.png)

Historical 3D model of the UIC campus with interactive information markers.

### Present Day UIC Quad

![Present Day UIC Quad](screenshots/uic-quad-today.png)

Present day campus model showing how the Quad has changed over time.

### Step Inside Mode

![Step Inside Mode](screenshots/step-inside.png)

Life size exploration of the Great Court with mini map navigation and historical photograph guidance.

## Development Process

The project combines historical research, 3D modeling, software development, and augmented reality to create an interactive educational experience.

The development process includes:

1. Researching historical campus locations and photographs.
2. Preparing 3D models representing the historical and present day campus.
3. Developing AR surface detection and model placement.
4. Implementing interactive controls and era switching functionality.
5. Developing information markers, navigation tools, and historical photograph overlays.
6. Testing the application through Unity XR Simulation and compatible iOS devices.

## Technologies Used

| Technology | Purpose |
|---|---|
| C# | Application logic and interactive features |
| Unity 6 | Application and 3D environment development |
| AR Foundation | Augmented reality functionality |
| Apple ARKit | iOS augmented reality support |
| Universal Render Pipeline | Rendering and visual effects |
| Xcode | Building and deploying the iOS application |
| Git and GitHub | Version control and collaboration |
| XR Simulation | Testing AR functionality within Unity |

## Technical Challenges and Solutions

### Realistic Model Placement

One challenge is making virtual objects appear naturally within the user's physical environment. Surface detection, realistic shadows, and people occlusion help create a more immersive experience.

### Historical and Present Day Transitions

Switching between two versions of the campus requires managing different 3D structures. Animated transitions and color coded highlights help users understand which buildings were removed or added.

### Historical Photograph Alignment

Aligning historical photographs with the virtual environment requires matching the original position and viewing direction. The Photographer's Spot feature guides users toward the correct location and orientation.

### AR Testing

Testing augmented reality features can require access to a compatible mobile device. Unity XR Simulation allows developers to test placement, movement, rotation, and navigation directly within the Unity Editor.

## Requirements

- Unity 6000.6.5f1 (Unity 6)
- Universal Render Pipeline
- AR Foundation 6.7
- Apple ARKit XR Plug-in 6.7
- Mac with Xcode
- ARKit-compatible iPhone
- iPhone with an A12 chip or newer for people occlusion

## Getting Started

1. Clone the repository.
2. Open the project in Unity Hub using Unity 6000.6.5f1.
3. Open `Assets/Scenes/ChicagoTimeMachine_AR.unity`.
4. Navigate to **File > Build Profiles**.
5. Select iOS and switch to the platform.
6. Build the project and open it in Xcode.
7. Configure signing and run the application on a connected iPhone.

## Testing in Unity

The application can also be tested without an iPhone using XR Simulation.

Enable XR Simulation under **Project Settings > XR Plug-in Management**, import a simulation environment, and press Play.

### Editor Controls

| Control | Action |
|---|---|
| Right mouse + WASD | Move and look around |
| Left click | Place or move the model |
| Scroll | Resize the model |
| Shift + scroll | Rotate the model |
| P | Print the current position for photograph alignment |

XR Simulation settings and environments are intended for local testing and should not be committed.

## Results and Future Improvements

The current version of Chicago Time Machine allows users to explore the UIC Quad through historical and present day 3D models. The application combines augmented reality, interactive navigation, historical photographs, and educational information into a single experience.

Future development includes expanding the application to additional campus locations.

| Location | Status |
|---|---|
| UIC Quad / Great Court | Implemented |
| Computer Design Research and Learning Center (CDRLC) | Planned |

## Credits

- **Developers:** Rishi Shah and Antonio Angeles Franco
- **Historical Photographs:** UIC Archives
- **3D Models:** Credit pending
- **University:** University of Illinois Chicago
