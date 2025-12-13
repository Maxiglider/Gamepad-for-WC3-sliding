# Gamepad for Warcraft III Sliding

Little C# tool for Warcraft III, allowing to control your hero on slide maps with a gamepad (XBOX controller, PS controller...).
Bacically it maps your gamepad controls to the mouse and keyboard.

For the first version, only an XBOX controller has been tested.

## Requirements

You need to have .NET 10.0 runtime installed on your computer.
You can download it from here : https://dotnet.microsoft.com/en-us/download/dotnet/thank-you/runtime-10.0.1-windows-x64-installer

## Preparation

1) After executing GamepadForWc3Sliding.exe, and your gamepad connected, you will first have to enable lock camera mode in your slide game.
Lock camera mode is mandatory for GamepadForWc3Sliding to work properly. Unfortunately it's not available in all slide maps.
To enable lock camera mode in MEC2 (maps made with Max Escape Creation tool : https://mec.maxslid.com), type the ingame command "-lockcam on", or just "-lc".


2) You have to inform the app about where your hero is located on the screen once lockcam enabled. To do that, move the mouse to the center of your hero on the ground, and press the "select button" of your gamepad.
This settings is automatically saved on your hard drive / SSD, for the next program launches.


3) Define your stop keyboard key. Automatically when you release the left stick (for hero to stop moving) on a walk terrain, the program will trigger a defined keyboard key, assumed it is linked to the "stop" action in the game. This way the hero will instantly stop moving and won't travel all the path through the last clicked location. By default the key is bound to "S" from the app, but often it is "C" in the game. To inform the app of this "stop key", you have to launch the app with the following argument: "--herostopkey=C". 
Example for a whole command from Windows "cmd" or Powershell tool : ".\GamepadForWc3Sliding.exe --herostopkey=C".
The keyboard key will be automatically saved on your hard drive / SSD, for the next program launches. 

## Controls

- Left stick to control hero on slide and walk terrain.
- Right stick to move the mouse manually (usage example: target a meteor).
- Right stick press to process a right click with the mouse (usage example: pick up a meteor or kill a monster with a meteor).
- For your best comfort, XYAB buttons (if your controller is an XBOX one) from your gamepad will trigger XYAB keyboard keys in the game. This way with MEC2 you can assign a command to these keys, and trigger them from the gamepad. Example: assign a "toggle lock camera" function to the "Y" button of your keyboard and gamepad: in the game send the command "-as y lc".
- Start button from your gamepad will trigger the "S" keyboard key.
- The directional pad will control the ingame camera with arrows keys (8 directions possible), when you're dead or not in lock camera mode.

## Additional controls

You have to know that to control your hero, the program applies autoclicks around the hero on a circle line, with a defined radius. The angle is determined by the angle you apply to the left stick when using it.
The program does no click when the stick is untouched.
There is a default radius, but you can change it with the left shoulder button (dicreasing radius) and the right shoulder button (increasing radius). It does not impact the gameplay, so just set this property to your best visual comfort.

You can change the sensitivity of the mouse controlled with the right stick, by pressing the left trigger button (dicreasing sensitivity) or the right trigger button (increasing the radius).

As said in the preparation section, the select button inform the app to where your hero is located, when on lock camera mode. Put the mouse at the bottom center of the hero and just press select once.

Both the selected radius, the mouse sensitivity and the location of the hero on the screen, are automatically saved on your hard drive / SSD, for the next program launches.

## All possible arguments to the app launching

- `--rightStickSensitivity=25.5`  
- `--circleDistance=350`  
- `--circleCenterX=960 --circleCenterY=540`  
- `--heroStopKey=F`  (default `S`)

All the arguments are saved on your hard drive / SSD for the next program launches (when you don't specify the arguments), on the app startup.

## Usage example (with default values)

`War3Gamepad.exe --rightStickSensitivity=30 --circleDistance=200 --herostopkey=S`

The circleCenterX/Y are by default dynamically bound to the center of your screen (or one of your screen if you have several ones).

## Settings save location on the HDD / SSD

`%LocalAppData%\War3Gamepad\settings.json`
