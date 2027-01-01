# Sculpt a model from a picture

The MCP server `sculpt` does not make a model. It checks your plan and your pictures, and you write the model in Blood.

## When to use it

| You need | Do this |
|---|---|
| A common thing: a crate, a tree, a knight | Download it with the server `assets`. That is faster and looks better |
| A simple shape: a wall, a platform, a coin | Write it with `GameObject.CreatePrimitive` |
| A special thing that must look like a picture you have | Sculpt it |
| A special thing without a picture | Ask the user for a picture first. Without one there is nothing to compare |

## Its pages are for TypeScript

Read them for the method, and translate the rest:

| The pages say | In this engine |
|---|---|
| A TypeScript factory in `src/render/` | A function in `scripts/<model>.blood` that returns a `GameObject` |
| `THREE.Group`, a named `Mesh` | A `GameObject` with named children |
| A three.js material | A Unity `Material` with the `Standard` shader. Unity lights and shadows then work |
| A browser screenshot | `engine shot` |
| `sculpt_gate_pass`, `sculpt_image_compare` | The tools are `sculpt_pass_gate` and `sculpt_compare` |
| `sculpt_image_inspect`, `userData`, `GLTFExporter` | Skip them |

## The steps

1. `sculpt_plan` with the path of the picture, one line about the model, and `tier: "simple"` for a small prop. Read the pages that it names with `sculpt_grimoire`.
2. Fill the `specTemplate` of the answer. Send it to `sculpt_spec_gate` until it says `valid: true`. Write no code before that.
3. Write the model for the first pass, `blockout`: only the big shapes, with the right proportions.
4. Take pictures from three sides. With the turntable below, `engine shot front.png 1`, `engine shot side.png 2` and `engine shot back.png 4`. Open each one: a model that is right only from the front is wrong.
5. `sculpt_compare` with the picture of the user and the shot with the nearest view. Its score is a hint, because the background and the light count too.
6. `sculpt_pass_gate` with that result and your own honest review: `{score, confidence, notes, criticalFeatures}`. On `advance`, start the next pass. On `retry`, fix what it names. On `stop`, show the user your best picture and ask.
7. Repeat steps 3 to 6 for the next passes. Skip `interaction-pass` for a model that does not move.

## Example

`scripts/barrel.blood`. The geometry is three.js, and the object and its material are Unity:

```blood
fn Paint(color: Color, metallic: f32, smoothness: f32) -> Material {
    let material = Material.new(Shader.Find("Standard"))
    material.color = color
    material.SetFloat("_Metallic", metallic)
    material.SetFloat("_Glossiness", smoothness)
    material
}

// One named part of a model. The geometry is three.js, the object and its material are Unity.
fn Part(parent: GameObject, name: str, geometry: three.BufferGeometry, material: Material) -> GameObject {
    let part = GameObject.new(name)
    part.transform.SetParent(parent.transform, false)
    part.AddComponent<MeshFilter>().sharedMesh = Mesh.fromGeometry(geometry)
    part.AddComponent<MeshRenderer>().sharedMaterial = material
    part
}

// Stands on y = 0 and is 1.2 m high.
pub fn Barrel() -> GameObject {
    let root = GameObject.new("Barrel")
    let wood = Paint(Color.new(0.42, 0.25, 0.12), 0.0, 0.25)
    let iron = Paint(Color.new(0.3, 0.3, 0.33), 0.9, 0.5)
    // The outline from the bottom to the top: radius, height.
    let outline = [three.Vector2.new(0.0, 0.0), three.Vector2.new(0.36, 0.0), three.Vector2.new(0.46, 0.35),
        three.Vector2.new(0.48, 0.6), three.Vector2.new(0.46, 0.85), three.Vector2.new(0.36, 1.2), three.Vector2.new(0.0, 1.2)]
    let _ = Part(root, "Body", three.LatheGeometry.new(outline, 32.0), wood)
    for i: i32 in 0..2 {
        let ring = Part(root, "Ring", three.TorusGeometry.new(0.46, 0.025, 8, 32), iron)
        ring.transform.localPosition = Vector3.new(0, 0.35 + i.to_f32() * 0.5, 0)
        ring.transform.localRotation = Quaternion.Euler(90, 0, 0)
    }
    root
}
```

`scripts/turntable.blood`, on the camera while you sculpt:

```blood
// Moves the camera around the model, 45 degrees for each second: a picture after 1, 2 and 4 seconds shows three sides.
pub struct Turntable { component: Component, distance: f32 = 3.0, height: f32 = 0.6 }

fn Turntable.LateUpdate(mut this: Turntable) {
    let side = Quaternion.Euler(15, Time.time * 45, 0)
    let center = Vector3.up * this.height
    transform.position = center - side * Vector3.forward * this.distance
    transform.rotation = side
}
```

## Rules

- Build from `three.LatheGeometry` (round things), `three.ExtrudeGeometry` (flat outlines), `three.RoundedBoxGeometry`, `three.CapsuleGeometry` and `three.TubeGeometry`. Find more with `engine api geometry`.
- Let the parts overlap a little. A gap between two parts shows from the side.
- Share one material between parts of the same kind.
- `Mesh.fromGeometry` gives no collider. Add a `BoxCollider` or a `CapsuleCollider` to the root.
- The Z axis of a `three` geometry points the other way. Place and turn the `GameObject`, not the geometry.
