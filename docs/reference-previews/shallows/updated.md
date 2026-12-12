# The Shallows · new character and door attack

[Sign in](../keeper-setup/02-account.jpg) · [Registration](../keeper-setup/02-register.jpg) · [Attack pose](door-reach.jpg) · [Play Mode checks](checks.txt)

The updated Tripo FBX and the matching JPG are stored in `Assets/_Project/Art/Characters/Drowned_Shallows`. Their source filenames were normalized for Unity. The original downloads are unchanged.

The [Blender build](../../../tools/shallows/build.py) rebinds the mesh to the shared Shallows rig, keeping the submerge clip compatible. The script uses Blender 4.5 bpy. The account screens show Thomas Crane in his boss form beside the lighthouse. After rebuilding, let Unity import the assets and use **TheLightHouse → Characters → Reimport Shallows**.

[ShallowsCheck](../../../Assets/_Project/Scripts/Editor/ShallowsCheck.cs) opens Act 5 in a disposable KeeperQA project. It checks the actual roster and spawn positions before disabling the automatic wave scheduler to control one figure. A test camera checks visibility at eye level. The test advances the figure, checks the attack state, renders an isolated portrait with a test light, then checks diversion, return, repel and dawn. The portrait shows the attack pose in isolation. During gameplay, watching a Drowned freezes it. This check does not time a full finale or measure frame pacing.
