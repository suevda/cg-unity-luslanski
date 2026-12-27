Blender/MakeLantern.py, which follows the spec below. The .blend is in Blender/ (outside Assets,
so Unity doesn't import it twice). Re-run it with:
  /Applications/Blender.app/Contents/MacOS/Blender --background --python Blender/MakeLantern.py

If Lantern.fbx is missing, Tools > Build Courtyard Scene uses a primitive placeholder
(cylinder + cube) in the same spot, so the scene still works.

Spec for the Blender model
- Object: a street lantern on a short pedestal (or a pedestal by itself)
- Size: about 0.4 m wide and 1.6 m tall. Origin at the BOTTOM centre, Z-up in Blender
  (the FBX exporter converts it to Unity's Y-up)
- About 500 triangles (check Overlays > Statistics); smooth shading with sharp edges marked
- One material slot only (the PBR material is assigned in Unity)
- UV-unwrapped: mark seams, Unwrap, no overlapping islands, about 2-4 px margin, keep texel density even
- Apply scale (Ctrl+A > Scale) before export
- Export: File > Export > FBX, "Selected Objects", Apply Scalings = "FBX All",
  Forward = -Z Forward, Up = Y Up, Mesh only, Apply Transform ticked
- The .blend is saved as Blender/Lantern.blend (tracked with Git LFS)
