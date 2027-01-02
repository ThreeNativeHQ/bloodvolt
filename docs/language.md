# Writing Unity scripts in Blood

Use the usual game package with a dependency on UnityEngine. The build rewrites game files in its temporary workspace. The [compiler probes](../bench/language/README.md) show the limits of Blood 0.0.23.

Each row names a check in [the game](../test/language/game/main.blood), the [tutorial scripts](../test/language/tutorial/game/scripts.blood) with their [C# twins](../test/language/tutorial/unity/Tutorial.cs), or the [test driver](../test/language.mjs). Run `node test/language.mjs` to compare with [Unity](../test/language/unity/Language.cs).

| C# | Blood | Check |
|---|---|---|
| `using UnityEngine;` | Omit it. Use bare names such as `Vector3`. | x |
| `new Vector3(1,2,3)` | `Vector3.new(1,2,3)` converts the literals to f32. | x |
| `new GameObject("Player")`, `new GameObject()` | `GameObject.new("Player")`, `GameObject.new()` | name, duration |
| `Mathf.Max(1,2)`, `Mathf.Max(3f,4f)` | `Mathf.Max(1,2)`, `Mathf.Max(3.0f32,4.0f32)` | overload |
| `v + -Vector3.up`, `v * 2`, `q * v`, `a == b` | Same operators and precedence | equal |
| `rb.transform.position += v` | Same. Evaluate the receiver once. | x |
| `rb.transform.position.x` | Read the field. Assigning to it is an error. | x, bad0 |
| `ParticleSystem.MainModule main` | `let main: ParticleSystem.MainModule` | duration |
| `HideFlags.HideInHierarchy \| HideFlags.HideInInspector` | Same flags and operator | flags |
| `camera.gameObject.name`, `box.enabled` | Same inherited properties | name, enabled |
| `Component c = rb;` | `let c: Component = rb` | cast |
| `var rb = GetComponent<Rigidbody>();` | `let rb = GetComponent<Rigidbody>()` | body |
| `go.AddComponent<Rigidbody>()`, `Instantiate(go)` | Same calls, with typed results | cast, clone |
| `class Mover : MonoBehaviour { public float speed = 5; }` | `pub struct Mover { component: Component, speed: f32 = 5.0 }` | speed |
| `void Awake()`, `void Start()`, `void Update()` | `fn Mover.Awake(mut this: Mover)` and likewise for Start and Update | speed, step |
| `transform.position += Vector3.up * speed * Time.deltaTime;` | `transform.position += Vector3.up * this.speed * Time.deltaTime` | step |
| `Inc(ref x, out y)` | Initialize both locals and pass `Inc(mut x, mut y)`. Declare both parameters with `mut`. | lambda |
| `rb == null` | Same. Object equality checks the lifetime of a handle. | destroyed |
| `c as Rigidbody`, `c is Rigidbody` | `asType<Rigidbody>(c)`, `isType<Rigidbody>(c)`. Also for an element: `asType<Button>(e.currentTarget)`. | cast |
| `yield return null;` | `yieldReturn(null)` | steps |
| `Apply(y, a => a + x)` | `Apply(y, { a => a + x })` | lambda |
| `play.clicked += () => Show(true);` | `play.clicked += { => this.Show(true) }`. A listener can use its script and its event, and no local of the method. | listeners |
| `play.clicked += StartGame;` | `play.clicked += this.StartGame` | listeners |
| `slider.RegisterValueChangedCallback(e => volume = e.newValue);` | `slider.RegisterValueChangedCallback({ e => this.volume = e.newValue })` | listeners |
| `root.Q(className: "card"); card.style.width = Length.Percent(50);` | The same text without `;`. Arguments by name come last, and not inside a `"${...}"`. | unity |
| `string title = "Score";` | `title: str = "Score"`, then `this.title = "Coins"` | text |
| `Label label;` with a string field | `label: Label = Label { text: "" }` | text |
| `int lives = 3;` in a method | `let lives: i32 = 3`. A bare number has no type by itself, and `count += 1` then stops the build. Each local can change, so there is no `let mut`. | memory |
| `KeyCode jump = KeyCode.Space;`, `(KeyCode)n`, `(int)jump` | `jump: KeyCode = KeyCode.Space`. An enum of Unity is an `i32`, so a cast is not necessary. | memory |
| `text.Substring(0, 3)`, `text.Length` | Same | memory |
| `score.ToString("N0")`, `seconds.ToString("F1")`, `lives.ToString()` | Same, with the formats `F`, `N`, `D` and `0.00` | unity |
| `int? last;` | `last: Option<i32> = .None`, then `this.last = .Some(points)` | last |
| `List<GameObject> items = new List<GameObject>();` | `items: Vec<GameObject> = Vec.new()`, then `this.items.push(item)`, `this.items.len()` or `this.items.Count`, `this.items[i]`, `this.items[i].amount -= 1` | first, count |
| `foreach (var item in items)` | `for item in this.items` | total |
| `List<Vector3> path = new List<Vector3>();` | `path: Vec<Vector3> = Vec.new()` | path |
| `Transform target;`, `Health health;` | `target: Transform = null`, `health: Health = null` | defaults |
| `static GameManager instance;`, `static int score;` | `pub struct GameManagerStatics { instance: GameManager = null, score: i32 = 0 }`. Use `GameManager.instance.AddScore(10)` and `GameManager.score += 1`. | score |
| `const float Speed = 5f;` | `const Speed: f32 = 5` at namespace scope | chase |
| `void OnTriggerEnter(Collider other)` | `fn Coin.OnTriggerEnter(this: Coin, other: Collider)` | score |
| `Instantiate(prefab, point, Quaternion.identity)` | `Instantiate(this.prefab, point, Quaternion.identity)` | first, total |
| `void LateUpdate()` with `Vector3.Lerp` | `fn FollowCamera.LateUpdate(mut this: FollowCamera)` with the same interpolation call | follow |
| `GetComponent<Health>().TakeDamage(10)` | Same typed script lookup and call | hp |
| `character.Move(motion * dt)` | `this.character.Move(motion * dt)` | jump |

## The sample game

[examples/game](../examples/game/main.blood) has a C# twin in [examples/game/unity](../examples/game/unity/Game.cs). `node test/game.mjs twin` compares the two: the same files, classes, fields and methods, and in each method the same names, numbers and texts. These are the only differences it allows, with the ones of the table above.

| C# | Blood | Where |
|---|---|---|
| `[RuntimeInitializeOnLoadMethod]` on a method of a static class | `pub fn RuntimeInitializeOnLoadMethod()`. Each app also has an empty `pub fn root() {}`. | main |
| `using UnityEngine.AI;` | Omit it. AI names are bare too. | enemy |
| `for (int i = 0; i < 5; i++)` | `for i: i32 in 0..5` | gameManager |
| `new[] { a, b }` | `[a, b]`. A list of float literals gives the type of its first: `[45.0f32, -45.0f32]`. | gameManager |
| `int rate = 44100;` | `let rate: i32 = 44100`. A bare integer is not an `i32`. | effects |
| `new float[n]`, then `data[i] = x` | `let data: Vec<f32> = Vec.new()`, then `data.push(x)` in the same order | effects |
| `new List<NavMeshBuildSource>()` | `let sources: Vec<NavMeshBuildSource> = Vec.new()` | gameManager |
| `walking ? "Run" : "Idle"` | `if walking { "Run" } else { "Idle" }` | playerController |
| `$"gem {score}"` | `"gem ${this.score}"` | gameManager |
| A field default `new Vector3(0f, 8f, -7f)` | `Vector3 { x: 0.0, y: 8.0, z: -7.0 }` | followCamera |
| A local or a field named `move` | `move` is a keyword. Use another name, or `r#move`. The same for `match`, `requires`, `ensures`, `test`, `region`, `race`, `all`, `quote`, `fork`, `scope`, `provide`, `try`, `recur` and `priv`. | playerController |
| `return box;` | The last expression of the function is its value. | gameManager |

## Runtime contract

A script declares its owner as `component: Component`. The build inserts registration at the start of the game's `RuntimeInitializeOnLoadMethod`. It rounds each stored field up to a multiple of eight bytes and uses PRD-003's `registerComponent(typeId, stride, dropRow, cloneRow)`. Transform uses 1. The other built-in component IDs start at 16 in sorted inventory order. Script IDs follow in source order across sorted files. IDs are internal to a build.

The generated script handle is Copy. AddComponent initializes the column from field defaults. GetComponent returns a handle to that same column. Give each script field a default. Its getter and setter look up the current address through `componentData` and access only the selected field. The owner handle itself stays out of the column.

The column owns strings, lists, options and records with owned fields. A list view keeps the component handle. Indexing, indexed assignment, push, length and iteration resolve the current row each time. Iteration reads the initial length once. Keep the length unchanged inside the loop. Cloning a row duplicates its owned values. Destroying it drops those values once. Direct handle fields register their offsets for remapping.

To share state, declare `FooStatics` next to `Foo`, a script or a plain struct such as `pub struct Foo {}`. Its fields are available as `Foo.field` in the same namespace. They initialize once per player in `stateRoot(2)`. Use a namespace constant for a value that cannot change.

For each callback present, the build emits a direct entry such as `Mover__Update(mut instance: game.Mover)`. The test drives these entries itself. PRD-004 owns scheduling, coroutine resumption and callback order. The tests use stand-ins for engine types being built in parallel, including the component type predicate, the yield operation and the clock. The Editor supplies the first update's actual delta time.

## Lighting a new scene

A camera starts with the procedural `Default-Skybox`. Standard materials receive ambient light and reflections from that sky. Add a directional light to set the sun angle, as in the [first scene](../test/first-use/app/main.blood).

```blood
let sun=GameObject.new().AddComponent<Light>()
sun.type=LightType.Directional
sun.transform().setRotation(Quaternion.Euler(50.0,-30.0f32,0.0))
```

With multiple directional lights, set `RenderSettings.sun` to choose one. Otherwise the strongest active directional light drives the sky. Use `camera.clearFlags=CameraClearFlags.SolidColor` for a solid background while keeping the sky lighting.
