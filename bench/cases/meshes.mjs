// node bench/cases/meshes.mjs <out.blood>   Writes the meshes of the stress scene as a function that makes them with
// Mesh.new(), because Resources.Load is not there yet. As the glTF import of Unity: X is negated, the winding turned.
import { readFileSync, writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'
import { dirname, join } from 'node:path'

const root = join(dirname(fileURLToPath(import.meta.url)), '../..')
const glb = readFileSync(join(root, '.tools/threeblood/examples/stress/assets/meshes.glb'))
const jsonLength = glb.readUInt32LE(12)
const gltf = JSON.parse(glb.subarray(20, 20 + jsonLength))
const bin = glb.subarray(20 + jsonLength + 8)
const read = index => {
  const a = gltf.accessors[index], view = gltf.bufferViews[a.bufferView]
  const [bytes, get] = { 5126: [4, 'readFloatLE'], 5123: [2, 'readUInt16LE'], 5125: [4, 'readUInt32LE'] }[a.componentType]
  const size = { SCALAR: 1, VEC2: 2, VEC3: 3 }[a.type]
  const at = (view.byteOffset ?? 0) + (a.byteOffset ?? 0)
  return Array.from({ length: a.count }, (_, i) => Array.from({ length: size }, (_, j) => bin[get](at + i * (view.byteStride ?? size * bytes) + j * bytes)))
}
const f = value => `${Math.fround(value)}`.replace(/^([^.e]+)$/, '$1.0') + 'f32'
const names = ['Ground', 'Trunk', 'Canopy', 'Rock', 'House', 'Roof', 'Crate', 'Barrel']
const out = ['// Made by bench/cases/meshes.mjs.', 'namespace game']
names.forEach((name, m) => {
  const primitive = gltf.meshes.find(mesh => mesh.name === name).primitives[0]
  const positions = read(primitive.attributes.POSITION), normals = read(primitive.attributes.NORMAL), uvs = read(primitive.attributes.TEXCOORD_0)
  const indices = read(primitive.indices).map(i => i[0])
  for (let i = 0; i < indices.length; i += 3) [indices[i + 1], indices[i + 2]] = [indices[i + 2], indices[i + 1]]
  const vector = ([x, y, z]) => `Vector3.new(${f(-x)}, ${f(y)}, ${f(z)})`
  out.push(`fn stressMesh${m}() -> Mesh {`, '    let mesh = Mesh.new()',
    `    let vertices: Vec<Vector3> = [${positions.map(vector).join(', ')}]`,
    `    let normals: Vec<Vector3> = [${normals.map(vector).join(', ')}]`,
    `    let uvs: Vec<Vector2> = [${uvs.map(([u, v]) => `Vector2.new(${f(u)}, ${f(1 - v)})`).join(', ')}]`,
    `    let triangles: Vec<i32> = [${indices.join(', ')}]`,
    '    mesh.vertices = vertices.view_of()', '    mesh.normals = normals.view_of()', '    mesh.uv = uvs.view_of()',
    '    mesh.triangles = triangles.view_of()', '    mesh', '}')
})
out.push('fn stressMesh(index: i32) -> Mesh {')
names.slice(0, -1).forEach((_, m) => out.push(`    if index == ${m} { return stressMesh${m}() }`))
out.push(`    stressMesh${names.length - 1}()`, '}')
writeFileSync(process.argv[2], out.join('\n') + '\n')
