// Every function of the library that takes values and returns values. See gen.mjs for the form of an entry.
const s = []
const e = (id, args, cs, bl) => s.push([id, args, cs, bl])
// Members with the same C# and Blood spelling apart from the mechanical changes of gen.mjs.
const same = (type, list) => { for (const [name, args, cs] of list) e(`${type}.${name}`, args, cs ?? `${type}.${name}(${args.split(' ').filter(Boolean).map((_, i) => 'a' + i).join(', ')})`) }

// ---------- Mathf ----------
same('Mathf', [
  ['Abs', 'f'], ['Acos', 'u'], ['Approximately', 'f f'], ['Asin', 'u'], ['Atan', 'f'], ['Atan2', 'f f'], ['Ceil', 'f'], ['CeilToInt', 'f'],
  ['Clamp', 'f f f'], ['Clamp01', 't'], ['ClosestPowerOfTwo', 'ip'], ['CorrelatedColorTemperatureToRGB', 'kel'], ['Cos', 'ang'],
  ['DeltaAngle', 'ang ang'], ['Exp', 'f'], ['FloatToHalf', 'f'], ['Floor', 'f'], ['FloorToInt', 'f'], ['Gamma', 'u p p'],
  ['GammaToLinearSpace', 't'], ['HalfToFloat', 'u16'], ['InverseLerp', 'f f f'], ['IsPowerOfTwo', 'ip'], ['Lerp', 'f f t'],
  ['LerpAngle', 'ang ang t'], ['LerpUnclamped', 'f f t'], ['LinearToGammaSpace', 't'], ['Log', 'p p'], ['Log10', 'p'], ['Max', 'f f'],
  ['Min', 'f f'], ['MoveTowards', 'f f f'], ['MoveTowardsAngle', 'ang ang f'], ['NextPowerOfTwo', 'ip'], ['PerlinNoise', 'f f'],
  ['PerlinNoise1D', 'f'], ['PingPong', 'f p'], ['Pow', 'p f'], ['Repeat', 'f p'], ['Round', 'f'], ['RoundToInt', 'f'], ['Sign', 'f'],
  ['Sin', 'ang'], ['SmoothStep', 'f f t'], ['Sqrt', 'p'], ['Tan', 'u']
])
e('Mathf.Abs#int', 'i', 'Mathf.Abs(a0)', 'Mathf.Abs__Int32(a0)')
e('Mathf.Clamp#int', 'i i i', 'Mathf.Clamp(a0, a1, a2)', 'Mathf.Clamp__Int32(a0, a1, a2)')
e('Mathf.Max#int', 'i i', 'Mathf.Max(a0, a1)', 'Mathf.Max__Int32_Int32(a0, a1)')
e('Mathf.Min#int', 'i i', 'Mathf.Min(a0, a1)', 'Mathf.Min__Int32_Int32(a0, a1)')
e('Mathf.Max#array', 'fs', 'Mathf.Max(a0)', 'Mathf.Max__SingleArray(a0)')
e('Mathf.Min#array', 'fs', 'Mathf.Min(a0)', 'Mathf.Min__SingleArray(a0)')
e('Mathf.Max#ints', 'is', 'Mathf.Max(a0)', 'Mathf.Max__Int32Array(a0)')
e('Mathf.Min#ints', 'is', 'Mathf.Min(a0)', 'Mathf.Min__Int32Array(a0)')
e('Mathf.Log#natural', 'p', 'Mathf.Log(a0)')
e('Mathf.PI', '', 'Mathf.PI, Mathf.Deg2Rad, Mathf.Rad2Deg, Mathf.Epsilon, Mathf.Infinity, Mathf.NegativeInfinity', 'Mathf.PI, Mathf.Deg2Rad, Mathf.Rad2Deg, Mathf.Epsilon, Mathf.Infinity, Mathf.NegativeInfinity')
e('Mathf.Deg2Rad', 'f', 'a0 * Mathf.Deg2Rad, a0 * Mathf.Rad2Deg')
e('Mathf.SmoothDamp', 'f f f p p p', 'var v = a2; var r = Mathf.SmoothDamp(a0, a1, ref v, a3, a4, a5); | r, v', 'var v = a2; var r = Mathf.SmoothDamp(a0, a1, mut v, a3, a4, a5); | r, v')
e('Mathf.SmoothDampAngle', 'ang ang f p p p', 'var v = a2; var r = Mathf.SmoothDampAngle(a0, a1, ref v, a3, a4, a5); | r, v', 'var v = a2; var r = Mathf.SmoothDampAngle(a0, a1, mut v, a3, a4, a5); | r, v')

// ---------- vectors ----------
for (const [V, a, n] of [['Vector2', 'v2', 2], ['Vector3', 'v3', 3], ['Vector4', 'v4', 4]]) {
  same(V, [['Distance', `${a} ${a}`], ['Dot', `${a} ${a}`], ['Lerp', `${a} ${a} t`], ['LerpUnclamped', `${a} ${a} t`], ['Max', `${a} ${a}`],
    ['Min', `${a} ${a}`], ['MoveTowards', `${a} ${a} f`]])
  e(`${V}.magnitude`, a, 'a0.magnitude, a0.sqrMagnitude', 'a0.magnitude(), a0.sqrMagnitude()')
  e(`${V}.sqrMagnitude`, a, 'a0.sqrMagnitude')
  e(`${V}.normalized`, a, 'a0.normalized')
  e(`${V}.Normalize`, a, 'var v = a0; v.Normalize(); | v, ' + (n === 2 ? 'a0.normalized' : `${V}.Normalize(a0)`),
    `var v = a0; v.Normalize(); | v, ${n === 2 ? 'a0.normalized()' : `${V}.Normalize__${V}(a0)`}`)
  e(`${V}.op_Addition`, `${a} ${a}`, 'a0 + a1', `${V}.op_Addition(a0, a1)`)
  e(`${V}.op_Subtraction`, `${a} ${a}`, 'a0 - a1', `${V}.op_Subtraction(a0, a1)`)
  e(`${V}.op_UnaryNegation`, a, '-a0', `${V}.op_UnaryNegation(a0)`)
  e(`${V}.op_Multiply`, `${a} f`, 'a0 * a1, a1 * a0', `${V}.op_Multiply(a0, a1), ${V}.op_Multiply__Single_${V}(a1, a0)`)
  e(`${V}.op_Division`, `${a} f`, 'a0 / a1', `${V}.op_Division(a0, a1)`)
  e(`${V}.op_Equality`, `${a} ${a}`, 'a0 == a1', `${V}.op_Equality(a0, a1)`)
  e(`${V}.op_Inequality`, `${a} ${a}`, 'a0 != a1', `${V}.op_Inequality(a0, a1)`)
  e(`${V}.Equals`, `${a} ${a}`, 'a0.Equals(a1)')
  e(`${V}.Set`, `${a} ${'f '.repeat(n).trim()}`, `var v = a0; v.Set(${[...Array(n)].map((_, i) => 'a' + (i + 1)).join(', ')}); | v`)
  e(`${V}.this[]`, `${a} f`, `var v = a0; v[${n - 1}] = a1; | v[0], v[1], v[${n - 1}], v`,
    `var v = a0; v.set_Item(${n - 1}, a1); | v.get_Item(0), v.get_Item(1), v.get_Item(${n - 1}), v`)
  e(`${V}.new`, 'f f f f', `new ${V}(${['a0', 'a1', 'a2', 'a3'].slice(0, n).join(', ')})`)
  e(`${V}.x`, a, ['a0.x', 'a0.y', 'a0.z', 'a0.w'].slice(0, n).join(', '))
  e(`${V}.ToString`, a, 'a0.ToString(), a0.ToString("F4"), a0.ToString("N1"), a0.ToString("E3"), a0.ToString("G")', 'a0.ToString(), a0.ToString("F4"), a0.ToString("N1"), a0.ToString("E3"), a0.ToString("G")')
  e(`${V}.zero`, '', `${V}.zero, ${V}.one, ${V}.positiveInfinity, ${V}.negativeInfinity${n < 4 ? `, ${V}.up, ${V}.down, ${V}.left, ${V}.right` : ''}${n === 3 ? ', Vector3.forward, Vector3.back' : ''}`)
  e(`${V}.kEpsilon`, '', `${V}.kEpsilon${n < 4 ? `, ${V}.kEpsilonNormalSqrt` : ''}`, `${V}.kEpsilon${n < 4 ? `, ${V}.kEpsilonNormalSqrt` : ''}`)
}
e('Vector3.new#2', 'f f', 'new Vector3(a0, a1)')
e('Vector4.new#3', 'f f f', 'new Vector4(a0, a1, a2), new Vector4(a0, a1)')
same('Vector2', [['Angle', 'v2 v2'], ['ClampMagnitude', 'v2 p'], ['Perpendicular', 'v2'], ['Reflect', 'v2 v2'], ['Scale', 'v2 v2'], ['SignedAngle', 'v2 v2']])
e('Vector2.SqrMagnitude', 'v2', 'Vector2.SqrMagnitude(a0), a0.SqrMagnitude()', 'Vector2.SqrMagnitude(a0), a0.SqrMagnitude()')
e('Vector2.Scale#instance', 'v2 v2', 'var v = a0; v.Scale(a1); | v', 'var v = a0; v.Scale__Vector2(a1); | v')
e('Vector2.op_Multiply#vector', 'v2 v2', 'a0 * a1, a0 / a1', 'Vector2.op_Multiply__Vector2_Vector2(a0, a1), Vector2.op_Division__Vector2_Vector2(a0, a1)')
e('Vector2.op_Implicit', 'v3 v2', '(Vector2)a0, (Vector3)a1', 'Vector2.op_Implicit(a0), Vector2.op_Implicit__Vector2(a1)')
e('Vector2.SmoothDamp', 'v2 v2 v2 p p p', 'var v = a2; var r = Vector2.SmoothDamp(a0, a1, ref v, a3, a4, a5); | r, v', 'var v = a2; var r = Vector2.SmoothDamp(a0, a1, mut v, a3, a4, a5); | r, v')

same('Vector3', [['Angle', 'v3 v3'], ['ClampMagnitude', 'v3 p'], ['Cross', 'v3 v3'], ['Magnitude', 'v3'], ['Project', 'v3 v3'], ['ProjectOnPlane', 'v3 v3'],
  ['Reflect', 'v3 v3'], ['Scale', 'v3 v3'], ['SignedAngle', 'v3 v3 v3'], ['Slerp', 'v3 v3 t'], ['SlerpUnclamped', 'v3 v3 t'],
  ['RotateTowards', 'v3 v3 f f'], ['SqrMagnitude', 'v3']])
e('Vector3.Scale#instance', 'v3 v3', 'var v = a0; v.Scale(a1); | v', 'var v = a0; v.Scale__Vector3(a1); | v')
e('Vector3.OrthoNormalize', 'v3 v3', 'var n = a0; var t = a1; Vector3.OrthoNormalize(ref n, ref t); | n, t', 'var n = a0; var t = a1; Vector3.OrthoNormalize(mut n, mut t); | n, t')
e('Vector3.OrthoNormalize#3', 'v3 v3 v3', 'var n = a0; var t = a1; var b = a2; Vector3.OrthoNormalize(ref n, ref t, ref b); | n, t, b',
  'var n = a0; var t = a1; var b = a2; Vector3.OrthoNormalize__Vector3_Vector3_Vector3(mut n, mut t, mut b); | n, t, b')
e('Vector3.SmoothDamp', 'v3 v3 v3 p p p', 'var v = a2; var r = Vector3.SmoothDamp(a0, a1, ref v, a3, a4, a5); | r, v', 'var v = a2; var r = Vector3.SmoothDamp(a0, a1, mut v, a3, a4, a5); | r, v')

same('Vector4', [['Magnitude', 'v4'], ['Project', 'v4 v4'], ['Scale', 'v4 v4'], ['SqrMagnitude', 'v4']])
e('Vector4.Scale#instance', 'v4 v4', 'var v = a0; v.Scale(a1); | v', 'var v = a0; v.Scale__Vector4(a1); | v')
e('Vector4.SqrMagnitude#instance', 'v4', 'a0.SqrMagnitude()', 'Vector4.SqrMagnitude(a0)')
e('Vector4.op_Implicit', 'v3 v4 v2', '(Vector4)a0, (Vector3)a1, (Vector4)a2, (Vector2)a1',
  'Vector4.op_Implicit(a0), Vector4.op_Implicit__Vector4(a1), Vector4.op_Implicit__Vector2(a2), Vector4.op_Implicit__Vector4_Vector2(a1)')

// ---------- integer vectors ----------
for (const [V, a, n, F] of [['Vector2Int', 'v2i', 2, 'v2'], ['Vector3Int', 'v3i', 3, 'v3']]) {
  same(V, [['CeilToInt', F], ['FloorToInt', F], ['RoundToInt', F], ['Distance', `${a} ${a}`], ['Max', `${a} ${a}`], ['Min', `${a} ${a}`], ['Scale', `${a} ${a}`]])
  e(`${V}.Scale#instance`, `${a} ${a}`, 'var v = a0; v.Scale(a1); | v', `var v = a0; v.Scale__${V}(a1); | v`)
  e(`${V}.Clamp`, `${a} ${a} ${a}`, 'var v = a0; v.Clamp(a1, a2); | v')
  e(`${V}.Set`, `${a} i i i`, `var v = a0; v.Set(${[...Array(n)].map((_, i) => 'a' + (i + 1)).join(', ')}); | v`)
  e(`${V}.Equals`, `${a} ${a}`, 'a0.Equals(a1)')
  e(`${V}.magnitude`, a, 'a0.magnitude, a0.sqrMagnitude', 'a0.magnitude(), a0.sqrMagnitude()')
  e(`${V}.sqrMagnitude`, a, 'a0.sqrMagnitude')
  e(`${V}.new`, 'i i i', `new ${V}(${['a0', 'a1', 'a2'].slice(0, n).join(', ')})`)
  e(`${V}.x`, a, ['a0.x', 'a0.y', 'a0.z'].slice(0, n).join(', '))
  e(`${V}.this[]`, `${a} i`, `var v = a0; v[${n - 1}] = a1; | v[0], v[1], v[${n - 1}], v`,
    `var v = a0; v.set_Item(${n - 1}, a1); | v.get_Item(0), v.get_Item(1), v.get_Item(${n - 1}), v`)
  e(`${V}.zero`, '', `${V}.zero, ${V}.one, ${V}.up, ${V}.down, ${V}.left, ${V}.right${n === 3 ? ', Vector3Int.forward, Vector3Int.back' : ''}`)
  e(`${V}.op_Addition`, `${a} ${a}`, 'a0 + a1', `${V}.op_Addition(a0, a1)`)
  e(`${V}.op_Subtraction`, `${a} ${a}`, 'a0 - a1', `${V}.op_Subtraction(a0, a1)`)
  e(`${V}.op_UnaryNegation`, a, '-a0', `${V}.op_UnaryNegation(a0)`)
  e(`${V}.op_Multiply`, `${a} ${a} i`, 'a0 * a1, a0 * a2, a2 * a0', `${V}.op_Multiply(a0, a1), ${V}.op_Multiply__${V}_Int32(a0, a2), ${V}.op_Multiply__Int32_${V}(a2, a0)`)
  e(`${V}.op_Division`, `${a} ip`, 'a0 / (a1 + 1)', `${V}.op_Division(a0, a1 + 1)`)
  e(`${V}.op_Equality`, `${a} ${a}`, 'a0 == a1', `${V}.op_Equality(a0, a1)`)
  e(`${V}.op_Inequality`, `${a} ${a}`, 'a0 != a1', `${V}.op_Inequality(a0, a1)`)
  e(`${V}.ToString`, a, 'a0.ToString(), a0.ToString("D3")', 'a0.ToString(), a0.ToString("D3")')
}
e('Vector2Int.op_Explicit', 'v2i', '(Vector3Int)a0', 'Vector2Int.op_Explicit(a0)')
e('Vector3Int.op_Explicit', 'v3i', '(Vector2Int)a0', 'Vector3Int.op_Explicit(a0)')
e('Vector2Int.op_Implicit', 'v2i', '(Vector2)a0', 'Vector2Int.op_Implicit(a0)')
e('Vector3Int.op_Implicit', 'v3i', '(Vector3)a0', 'Vector3Int.op_Implicit(a0)')
e('Vector3Int.new#2', 'i i', 'new Vector3Int(a0, a1)')

// ---------- Quaternion ----------
same('Quaternion', [['Angle', 'qu qu'], ['Dot', 'q q'], ['AngleAxis', 'ang v3'], ['FromToRotation', 'v3 v3'], ['Inverse', 'qu'], ['Lerp', 'qu qu t'],
  ['LerpUnclamped', 'qu qu t'], ['RotateTowards', 'qu qu ang'], ['Slerp', 'qu qu t'], ['SlerpUnclamped', 'qu qu t']])
e('Quaternion.Euler', 'ang ang ang v3', 'Quaternion.Euler(a0, a1, a2), Quaternion.Euler(a3)', 'Quaternion.Euler(a0, a1, a2), Quaternion.Euler__Vector3(a3)')
e('Quaternion.LookRotation', 'v3 v3', 'Quaternion.LookRotation(a0, a1), Quaternion.LookRotation(a0)')
e('Quaternion.Normalize', 'q', 'var v = a0; v.Normalize(); | Quaternion.Normalize(a0), v', 'var v = a0; v.Normalize(); | Quaternion.Normalize__Quaternion(a0), v')
e('Quaternion.normalized', 'q', 'a0.normalized')
e('Quaternion.Set', 'q f f f f', 'var v = a0; v.Set(a1, a2, a3, a4); | v')
e('Quaternion.SetFromToRotation', 'v3 v3', 'var v = Quaternion.identity; v.SetFromToRotation(a0, a1); | v', 'var v = Quaternion.identity(); v.SetFromToRotation(a0, a1); | v')
e('Quaternion.SetLookRotation', 'v3 v3', 'var v = Quaternion.identity; var w = Quaternion.identity; v.SetLookRotation(a0); w.SetLookRotation(a0, a1); | v, w',
  'var v = Quaternion.identity(); var w = Quaternion.identity(); v.SetLookRotation(a0); w.SetLookRotation(a0, a1); | v, w')
e('Quaternion.ToAngleAxis', 'qu', 'a0.ToAngleAxis(out var deg, out var axis); | deg, axis', 'var deg: f32 = 0.0; var axis = Vector3.zero(); a0.ToAngleAxis(mut deg, mut axis); | deg, axis')
e('Quaternion.eulerAngles', 'qu ang ang ang', 'var v = a0; var w = Quaternion.identity; w.eulerAngles = new Vector3(a1, a2, a3); | v.eulerAngles, w, Quaternion.Euler(a1, a2, a3).eulerAngles',
  'var v = a0; var w = Quaternion.identity(); w.setEulerAngles(Vector3.new(a1, a2, a3)); | v.eulerAngles(), w, Quaternion.Euler(a1, a2, a3).eulerAngles()')
e('Quaternion.eulerAngles#raw', 'q', 'a0.eulerAngles')
e('Quaternion.Equals', 'qu qu', 'a0.Equals(a1)')
e('Quaternion.identity', '', 'Quaternion.identity, Quaternion.kEpsilon', 'Quaternion.identity(), Quaternion.kEpsilon')
e('Quaternion.kEpsilon', '', 'Quaternion.kEpsilon', 'Quaternion.kEpsilon')
e('Quaternion.new', 'f f f f', 'new Quaternion(a0, a1, a2, a3)')
e('Quaternion.x', 'q', 'a0.x, a0.y, a0.z, a0.w')
e('Quaternion.this[]', 'q f', 'var v = a0; v[3] = a1; v[1] = a1; | v[0], v[1], v[3], v', 'var v = a0; v.set_Item(3, a1); v.set_Item(1, a1); | v.get_Item(0), v.get_Item(1), v.get_Item(3), v')
e('Quaternion.op_Multiply', 'qu qu', 'a0 * a1', 'Quaternion.op_Multiply(a0, a1)')
e('Quaternion.op_Multiply#vector', 'q v3', 'a0 * a1', 'Quaternion.op_Multiply__Vector3(a0, a1)')
e('Quaternion.op_Equality', 'qu qu', 'a0 == a1, a0 == a0, a0 != a1', 'Quaternion.op_Equality(a0, a1), Quaternion.op_Equality(a0, a0), Quaternion.op_Inequality(a0, a1)')
e('Quaternion.op_Inequality', 'qu qu', 'a0 != a1', 'Quaternion.op_Inequality(a0, a1)')
e('Quaternion.ToString', 'q', 'a0.ToString(), a0.ToString("F2")', 'a0.ToString(), a0.ToString("F2")')

// ---------- Matrix4x4 ----------
e('Matrix4x4.TRS', 'v3 qu v3', 'Matrix4x4.TRS(a0, a1, a2)')
e('Matrix4x4.SetTRS', 'v3 qu v3', 'var m = Matrix4x4.zero; m.SetTRS(a0, a1, a2); | m', 'var m = Matrix4x4.zero(); m.SetTRS(a0, a1, a2); | m')
same('Matrix4x4', [['Translate', 'v3'], ['Scale', 'v3'], ['Rotate', 'qu'], ['Frustum', 'f f f f p p'], ['Ortho', 'f f f f p p'], ['Perspective', 'p p p p'],
  ['LookAt', 'v3 v3 v3'], ['Determinant', 'mg'], ['Inverse', 'm'], ['Transpose', 'mg']])
e('Matrix4x4.Inverse#general', 'mg', 'Matrix4x4.Inverse(a0)')
e('Matrix4x4.inverse', 'm', 'a0.inverse')
e('Matrix4x4.transpose', 'mg', 'a0.transpose')
e('Matrix4x4.determinant', 'm mg', 'a0.determinant, a1.determinant')
e('Matrix4x4.Inverse3DAffine', 'm mg', 'var r = Matrix4x4.identity; var s = Matrix4x4.identity; var x = Matrix4x4.Inverse3DAffine(a0, ref r); var y = Matrix4x4.Inverse3DAffine(a1, ref s); | x, r, y, s',
  'var r = Matrix4x4.identity(); var s = Matrix4x4.identity(); var x = Matrix4x4.Inverse3DAffine(a0, mut r); var y = Matrix4x4.Inverse3DAffine(a1, mut s); | x, r, y, s')
e('Matrix4x4.Frustum#planes', 'f f f f p p', 'var p = new FrustumPlanes(); p.left = a0; p.right = a1; p.bottom = a2; p.top = a3; p.zNear = a4; p.zFar = a5; | Matrix4x4.Frustum(p)',
  'var p = FrustumPlanes { left: a0, right: a1, bottom: a2, top: a3, zNear: a4, zFar: a5 } | Matrix4x4.Frustum__FrustumPlanes(p)')
e('Matrix4x4.decomposeProjection', 'f f f f p p', 'var p = Matrix4x4.Frustum(a0, a1, a2, a3, a4, a4 + a5).decomposeProjection; var o = Matrix4x4.Ortho(a0, a1, a2, a3, a4, a4 + a5).decomposeProjection; | p.left, p.right, p.bottom, p.top, p.zNear, p.zFar, o.left, o.right, o.bottom, o.top, o.zNear, o.zFar',
  'var p = Matrix4x4.Frustum(a0, a1, a2, a3, a4, a4 + a5).decomposeProjection(); var o = Matrix4x4.Ortho(a0, a1, a2, a3, a4, a4 + a5).decomposeProjection() | p.left, p.right, p.bottom, p.top, p.zNear, p.zFar, o.left, o.right, o.bottom, o.top, o.zNear, o.zFar')
e('Matrix4x4.MultiplyPoint', 'mg v3', 'a0.MultiplyPoint(a1)')
e('Matrix4x4.MultiplyPoint3x4', 'mg v3', 'a0.MultiplyPoint3x4(a1)')
e('Matrix4x4.MultiplyVector', 'mg v3', 'a0.MultiplyVector(a1)')
e('Matrix4x4.op_Multiply', 'm mg', 'a0 * a1', 'Matrix4x4.op_Multiply(a0, a1)')
e('Matrix4x4.op_Multiply#vector', 'mg v4', 'a0 * a1', 'Matrix4x4.op_Multiply__Vector4(a0, a1)')
e('Matrix4x4.GetColumn', 'mg', 'a0.GetColumn(0), a0.GetColumn(3)')
e('Matrix4x4.GetRow', 'mg', 'a0.GetRow(0), a0.GetRow(3)')
e('Matrix4x4.SetColumn', 'mg v4', 'var m = a0; m.SetColumn(2, a1); | m')
e('Matrix4x4.SetRow', 'mg v4', 'var m = a0; m.SetRow(2, a1); | m')
e('Matrix4x4.GetPosition', 'm', 'a0.GetPosition()')
e('Matrix4x4.rotation', 'm', 'a0.rotation')
e('Matrix4x4.lossyScale', 'm', 'a0.lossyScale')
e('Matrix4x4.ValidTRS', 'm mg', 'a0.ValidTRS(), a1.ValidTRS()')
e('Matrix4x4.TransformPlane', 'm plane', 'a0.TransformPlane(a1)')
e('Matrix4x4.isIdentity', 'm', 'a0.isIdentity, Matrix4x4.identity.isIdentity', 'a0.isIdentity(), Matrix4x4.identity().isIdentity()')
e('Matrix4x4.identity', '', 'Matrix4x4.identity, Matrix4x4.zero', 'Matrix4x4.identity(), Matrix4x4.zero()')
e('Matrix4x4.zero', '', 'Matrix4x4.zero')
e('Matrix4x4.new', 'v4 v4 v4 v4', 'new Matrix4x4(a0, a1, a2, a3)')
e('Matrix4x4.m00', 'mg', 'a0.m00, a0.m01, a0.m02, a0.m03, a0.m10, a0.m11, a0.m12, a0.m13, a0.m20, a0.m21, a0.m22, a0.m23, a0.m30, a0.m31, a0.m32, a0.m33')
e('Matrix4x4.this[]', 'mg f', 'var m = a0; m[6] = a1; m[2, 1] = a1 + 1; | m[0], m[6], m[9], m[1, 2], m[2, 1], m',
  'var m = a0; m.set_Item(6, a1); m.set_Item__Int32_Int32(2, 1, a1 + 1.0) | m.get_Item(0), m.get_Item(6), m.get_Item(9), m.get_Item__Int32_Int32(1, 2), m.get_Item__Int32_Int32(2, 1), m')
e('Matrix4x4.op_Equality', 'm m', 'a0 == a1, a0 == a0', 'Matrix4x4.op_Equality(a0, a1), Matrix4x4.op_Equality(a0, a0)')
e('Matrix4x4.op_Inequality', 'm m', 'a0 != a1', 'Matrix4x4.op_Inequality(a0, a1)')
e('Matrix4x4.Equals', 'm m', 'a0.Equals(a1), a0.Equals(a0)')
e('Matrix4x4.ToString', 'm', 'a0.ToString(), a0.ToString("F1")', 'a0.ToString(), a0.ToString("F1")')

// ---------- Color, Color32, ColorUtility ----------
const COLORS = [
  'aliceBlue antiqueWhite aquamarine azure beige bisque black blanchedAlmond blue blueViolet brown burlywood cadetBlue chartreuse chocolate clear coral',
  'cornflowerBlue cornsilk crimson cyan darkBlue darkCyan darkGoldenRod darkGray darkGreen darkKhaki darkMagenta darkOliveGreen darkOrange darkOrchid',
  'darkRed darkSalmon darkSeaGreen darkSlateBlue darkSlateGray darkTurquoise darkViolet deepPink deepSkyBlue dimGray dodgerBlue firebrick floralWhite',
  'forestGreen gainsboro ghostWhite gold goldenRod gray gray1 gray2 gray3 gray4 gray5 gray6 gray7 gray8 gray9 green greenYellow grey honeydew hotPink',
  'indianRed indigo ivory khaki lavender lavenderBlush lawnGreen lemonChiffon lightBlue lightCoral lightCyan lightGoldenRod lightGoldenRodYellow',
  'lightGray lightGreen lightPink lightSalmon lightSeaGreen lightSkyBlue lightSlateBlue lightSlateGray lightSteelBlue lightYellow limeGreen linen magenta',
  'maroon mediumAquamarine mediumBlue mediumOrchid mediumPurple mediumSeaGreen mediumSlateBlue mediumSpringGreen mediumTurquoise mediumVioletRed',
  'midnightBlue mintCream mistyRose moccasin navajoWhite navyBlue oldLace olive oliveDrab orange orangeRed orchid paleGoldenRod paleGreen paleTurquoise',
  'paleVioletRed papayaWhip peachPuff peru pink plum powderBlue purple rebeccaPurple red rosyBrown royalBlue saddleBrown salmon sandyBrown seaGreen',
  'seashell sienna silver skyBlue slateBlue slateGray snow softBlue softGreen softRed softYellow springGreen steelBlue tan teal thistle tomato turquoise',
  'violet violetRed wheat white whiteSmoke yellow yellowGreen yellowNice'
].join(' ').split(' ')
e('Color.white', '', COLORS.map(n => 'Color.' + n).join(', '), COLORS.map(n => 'Color.' + n + '()').join(', '))
e('Color.new', 'f f f f', 'new Color(a0, a1, a2), new Color(a0, a1, a2, a3)')
e('Color.op_Addition', 'c c', 'a0 + a1, a0 - a1, a0 * a1', 'Color.op_Addition(a0, a1), Color.op_Subtraction(a0, a1), Color.op_Multiply(a0, a1)')
e('Color.op_Multiply', 'c v4 f', 'a0 * a1, a0 * a2, a2 * a0, a0 / a2', 'Color.op_Multiply__Color_Vector4(a0, a1), Color.op_Multiply__Color_Single(a0, a2), Color.op_Multiply__Single_Color(a2, a0), Color.op_Division(a0, a2)')
e('Color.op_Equality', 'c c', 'a0 == a1, a0 != a1, a0 == a0, a0.Equals(a1), a0.Equals(a0)', 'Color.op_Equality(a0, a1), Color.op_Inequality(a0, a1), Color.op_Equality(a0, a0), a0.Equals(a1), a0.Equals(a0)')
e('Color.op_Implicit', 'c v4', '(Vector4)a0, (Color)a1', 'Color.op_Implicit(a0), Color.op_Implicit__Vector4(a1)')
e('Color.Lerp', 'c c t', 'Color.Lerp(a0, a1, a2), Color.LerpUnclamped(a0, a1, a2)')
e('Color.this[]', 'c f', 'var c = a0; c[2] = a1; | c[0], c[1], c[2], c[3], c', 'var c = a0; c.set_Item(2, a1) | c.get_Item(0), c.get_Item(1), c.get_Item(2), c.get_Item(3), c')
e('Color.grayscale', 'c', 'a0.grayscale, a0.maxColorComponent, a0.linear, a0.gamma')
e('Color.HSVToRGB', 't t t b', 'Color.HSVToRGB(a0, a1, a2), Color.HSVToRGB(a0, a1, a2, a3)')
e('Color.HSVToRGB#wide', 'f f f', 'Color.HSVToRGB(a0, a1, a2), Color.HSVToRGB(a0, a1, a2, false)', 'Color.HSVToRGB(a0, a1, a2), Color.HSVToRGB(a0, a1, a2, false)')
e('Color.RGBToHSV', 'c', 'float h, s, v; Color.RGBToHSV(a0, out h, out s, out v); | h, s, v', 'var h = 0.0f32; var s = 0.0f32; var v = 0.0f32; Color.RGBToHSV(a0, mut h, mut s, mut v) | h, s, v')
e('Color.ToString', 'c', 'a0.ToString(), a0.ToString("F1"), a0.ToString("N0")', 'a0.ToString(), a0.ToString("F1"), a0.ToString("N0")')
e('Color32.new', 'c32', 'new Color32(a0.r, a0.g, a0.b, a0.a)')
e('Color32.Lerp', 'c32 c32 t', 'Color32.Lerp(a0, a1, a2), Color32.LerpUnclamped(a0, a1, a2)')
e('Color32.op_Implicit', 'c', '(Color32)a0', 'Color32.op_Implicit(a0)')
e('Color32.op_Implicit#color', 'c32', '(Color)a0', 'Color32.op_Implicit__Color32(a0)')
e('Color32.this[]', 'c32 c32', 'var c = a0; c[1] = a1[2]; | c[0], c[1], c[2], c[3], c', 'var c = a0; c.set_Item(1, a1.get_Item(2)) | c.get_Item(0), c.get_Item(1), c.get_Item(2), c.get_Item(3), c')
e('Color32.Equals', 'c32 c32', 'a0.Equals(a1), a0.Equals(a0)')
e('Color32.ToString', 'c32', 'a0.ToString(), a0.ToString("D3")', 'a0.ToString(), a0.ToString("D3")')
e('ColorUtility.ToHtmlStringRGB', 'c', 'ColorUtility.ToHtmlStringRGB(a0), ColorUtility.ToHtmlStringRGBA(a0)')
e('ColorUtility.TryParseHtmlString', 'html', 'Color c; var ok = ColorUtility.TryParseHtmlString(a0, out c); | ok, c', 'var c = Color {}; var ok = ColorUtility.TryParseHtmlString(a0, mut c) | ok, c')

// ---------- Bounds, BoundsInt, BoundingSphere ----------
// An entry whose Blood spelling differs only in the mechanical ways shares one text.
const one = (id, args, cs) => e(id, args, cs, cs)
e('Bounds.new', 'v3 v3', 'var b = new Bounds(a0, a1); | b, b.size, b.min, b.max', 'var b = Bounds.new(a0, a1) | b, b.size(), b.min(), b.max()')
e('Bounds.size', 'bounds v3', 'var b = a0; b.size = a1; var c = a0; c.min = a1; var d = a0; d.max = a1; | b, c, d', 'var b = a0; b.setSize(a1); var c = a0; c.setMin(a1); var d = a0; d.setMax(a1) | b, c, d')
e('Bounds.SetMinMax', 'v3 v3', 'var b = new Bounds(); b.SetMinMax(a0, a1); | b', 'var b = Bounds {}; b.SetMinMax(a0, a1) | b')
e('Bounds.Encapsulate', 'bounds v3 bounds', 'var b = a0; b.Encapsulate(a1); var c = a0; c.Encapsulate(a2); | b, c', 'var b = a0; b.Encapsulate(a1); var c = a0; c.Encapsulate__Bounds(a2) | b, c')
e('Bounds.Expand', 'bounds f v3', 'var b = a0; b.Expand(a1); var c = a0; c.Expand(a2); | b, c', 'var b = a0; b.Expand(a1); var c = a0; c.Expand__Vector3(a2) | b, c')
one('Bounds.Contains', 'bounds v3', 'a0.Contains(a1), a0.ClosestPoint(a1), a0.SqrDistance(a1)')
e('Bounds.Contains#near', 'bounds v3', 'var p = a0.center + Vector3.Scale(a0.extents, a1 * 0.15f); | a0.Contains(p), a0.ClosestPoint(p), a0.SqrDistance(p)',
  'var p = Vector3.op_Addition(a0.center, Vector3.Scale(a0.extents, Vector3.op_Multiply(a1, 0.15))) | a0.Contains(p), a0.ClosestPoint(p), a0.SqrDistance(p)')
one('Bounds.Intersects', 'bounds bounds', 'a0.Intersects(a1), a0.Intersects(a0)')
e('Bounds.IntersectRay', 'bounds v3', 'var ray = new Ray(a1, a0.center - a1); float d; var hit = a0.IntersectRay(ray, out d); var inside = new Ray(a0.center, a1); float f; var from = a0.IntersectRay(inside, out f); | a0.IntersectRay(ray), hit, d, from, f',
  'var ray = Ray.new(a1, Vector3.op_Subtraction(a0.center, a1)); var d = 0.0f32; var hit = a0.IntersectRay__Ray_Single(ray, mut d); var inside = Ray.new(a0.center, a1); var f = 0.0f32; var from = a0.IntersectRay__Ray_Single(inside, mut f) | a0.IntersectRay(ray), hit, d, from, f')
e('Bounds.IntersectRay#any', 'bounds ray', 'float d; var hit = a0.IntersectRay(a1, out d); | hit, hit ? d : 0f', 'var d = 0.0f32; var hit = a0.IntersectRay__Ray_Single(a1, mut d) | hit, if hit { d } else { 0.0f32 }')
e('Bounds.op_Equality', 'bounds bounds', 'a0 == a1, a0 == a0, a0 != a1, a0.Equals(a1), a0.Equals(a0)', 'Bounds.op_Equality(a0, a1), Bounds.op_Equality(a0, a0), Bounds.op_Inequality(a0, a1), a0.Equals(a1), a0.Equals(a0)')
one('Bounds.ToString', 'bounds', 'a0.ToString(), a0.ToString("F1")')
e('BoundsInt.new', 'v3i v3i', 'var b = new BoundsInt(a0, a1); var c = new BoundsInt(a0.x, a0.y, a0.z, a1.x, a1.y, a1.z); | b, c, b.xMin, b.yMin, b.zMin, b.xMax, b.yMax, b.zMax, b.min, b.max, b.center, b.x, b.y, b.z',
  'var b = BoundsInt.new__Vector3Int_Vector3Int(a0, a1); var c = BoundsInt.new(a0.x, a0.y, a0.z, a1.x, a1.y, a1.z) | b, c, b.xMin(), b.yMin(), b.zMin(), b.xMax(), b.yMax(), b.zMax(), b.min(), b.max(), b.center(), b.x(), b.y(), b.z()')
e('BoundsInt.xMin', 'boundsi v3i', 'var b = a0; b.xMin = a1.x; b.yMin = a1.y; b.zMin = a1.z; var c = a0; c.xMax = a1.x; c.yMax = a1.y; c.zMax = a1.z; | b, c',
  'var b = a0; b.setXMin(a1.x); b.setYMin(a1.y); b.setZMin(a1.z); var c = a0; c.setXMax(a1.x); c.setYMax(a1.y); c.setZMax(a1.z) | b, c')
e('BoundsInt.min', 'boundsi v3i', 'var b = a0; b.min = a1; var c = a0; c.max = a1; var d = a0; d.x = a1.x; d.y = a1.y; d.z = a1.z; var f = a0; f.position = a1; var h = a0; h.size = a1; | b, c, d, f, h',
  'var b = a0; b.setMin(a1); var c = a0; c.setMax(a1); var d = a0; d.setX(a1.x); d.setY(a1.y); d.setZ(a1.z); var f = a0; f.position = a1; var h = a0; h.size = a1 | b, c, d, f, h')
e('BoundsInt.SetMinMax', 'v3i v3i', 'var b = new BoundsInt(); b.SetMinMax(a0, a1); | b', 'var b = BoundsInt {}; b.SetMinMax(a0, a1) | b')
one('BoundsInt.Contains', 'boundsi v3i', 'a0.Contains(a1), a0.Contains(a0.position)')
one('BoundsInt.ClampToBounds', 'boundsi boundsi', 'var b = a0; b.ClampToBounds(a1); | b')
e('BoundsInt.op_Equality', 'boundsi boundsi', 'a0 == a1, a0 == a0, a0 != a1, a0.Equals(a1), a0.Equals(a0)', 'BoundsInt.op_Equality(a0, a1), BoundsInt.op_Equality(a0, a0), BoundsInt.op_Inequality(a0, a1), a0.Equals(a1), a0.Equals(a0)')
one('BoundsInt.ToString', 'boundsi', 'a0.ToString(), a0.ToString("D2")')
e('BoundsInt.allPositionsWithin', 'v3i v3i', 'var b = new BoundsInt(a0, new Vector3Int(a1.x % 4, a1.y % 4, a1.z % 4)); var list = new List<Vector3Int>(); foreach (var p in b.allPositionsWithin) list.Add(p); | list',
  'var b = BoundsInt.new__Vector3Int_Vector3Int(a0, Vector3Int.new(a1.x % 4i32, a1.y % 4i32, a1.z % 4i32)); var walk = b.allPositionsWithin(); var list: Vec<Vector3Int> = Vec.new(); while walk.MoveNext() { list.push(walk.Current()) } | *list')
e('BoundingSphere.new', 'v3 f v4', 'var a = new BoundingSphere(a0, a1); var b = new BoundingSphere(a2); | a.position, a.radius, b.position, b.radius', 'var a = BoundingSphere.new(a0, a1); var b = BoundingSphere.new__Vector4(a2) | a.position, a.radius, b.position, b.radius')

// ---------- Rect, RectInt, RangeInt, RectOffset ----------
e('Rect.new', 'rect v2 v2', 'var b = new Rect(a0); var c = new Rect(a1, a2); | b, c, Rect.zero, a0.position, a0.size, a0.center, a0.xMin, a0.yMin, a0.xMax, a0.yMax, a0.min, a0.max',
  'var b = Rect.new__Rect(a0); var c = Rect.new__Vector2_Vector2(a1, a2) | b, c, Rect.zero(), a0.position(), a0.size(), a0.center(), a0.xMin(), a0.yMin(), a0.xMax(), a0.yMax(), a0.min(), a0.max()')
e('Rect.xMin', 'rect v2', 'var b = a0; b.xMin = a1.x; b.yMin = a1.y; var c = a0; c.xMax = a1.x; c.yMax = a1.y; | b, c', 'var b = a0; b.setXMin(a1.x); b.setYMin(a1.y); var c = a0; c.setXMax(a1.x); c.setYMax(a1.y) | b, c')
e('Rect.position', 'rect v2', 'var b = a0; b.min = a1; var c = a0; c.max = a1; var d = a0; d.center = a1; var f = a0; f.position = a1; var h = a0; h.size = a1; | b, c, d, f, h',
  'var b = a0; b.setMin(a1); var c = a0; c.setMax(a1); var d = a0; d.setCenter(a1); var f = a0; f.setPosition(a1); var h = a0; h.setSize(a1) | b, c, d, f, h')
one('Rect.MinMaxRect', 'f f f f', 'Rect.MinMaxRect(a0, a1, a2, a3)')
one('Rect.Set', 'rect f f f f', 'var b = a0; b.Set(a1, a2, a3, a4); | b')
e('Rect.Contains', 'rect v2 v3 b', 'a0.Contains(a1), a0.Contains(a2), a0.Contains(a2, a3)', 'a0.Contains(a1), a0.Contains__Vector3(a2), a0.Contains__Vector3(a2, a3)')
e('Rect.Contains#near', 'rect v2 b', 'var p = a0.position + Vector2.Scale(a0.size, a1 * 0.15f); | a0.Contains(p), a0.Contains((Vector3)p, a2)',
  'var p = Vector2.op_Addition(a0.position(), Vector2.Scale(a0.size(), Vector2.op_Multiply(a1, 0.15))) | a0.Contains(p), a0.Contains__Vector3(Vector3.new(p.x, p.y, 0.0), a2)')
one('Rect.Overlaps', 'rect rect b', 'a0.Overlaps(a1), a0.Overlaps(a1, a2), a0.Overlaps(a0, a2)')
e('Rect.NormalizedToPoint', 'rect v2', 'Rect.NormalizedToPoint(a0, a1), Rect.PointToNormalized(a0, a1), Rect.NormalizedToPoint(a0, a1 * 0.1f), Rect.PointToNormalized(a0, a1 * 0.1f)',
  'Rect.NormalizedToPoint(a0, a1), Rect.PointToNormalized(a0, a1), Rect.NormalizedToPoint(a0, Vector2.op_Multiply(a1, 0.1)), Rect.PointToNormalized(a0, Vector2.op_Multiply(a1, 0.1))')
e('Rect.op_Equality', 'rect rect', 'a0 == a1, a0 == a0, a0 != a1, a0.Equals(a1), a0.Equals(a0)', 'Rect.op_Equality(a0, a1), Rect.op_Equality(a0, a0), Rect.op_Inequality(a0, a1), a0.Equals(a1), a0.Equals(a0)')
one('Rect.ToString', 'rect', 'a0.ToString(), a0.ToString("F1")')
e('RectInt.new', 'recti v2i v2i', 'var c = new RectInt(a1, a2); var d = new RectInt(a0.x, a0.y, a0.width, a0.height); | d, c, RectInt.zero, a0.position, a0.size, a0.center, a0.xMin, a0.yMin, a0.xMax, a0.yMax, a0.min, a0.max',
  'var c = RectInt.new__Vector2Int_Vector2Int(a1, a2); var d = RectInt.new(a0.x, a0.y, a0.width, a0.height) | d, c, RectInt.zero(), a0.position(), a0.size(), a0.center(), a0.xMin(), a0.yMin(), a0.xMax(), a0.yMax(), a0.min(), a0.max()')
e('RectInt.xMin', 'recti v2i', 'var b = a0; b.xMin = a1.x; b.yMin = a1.y; var c = a0; c.xMax = a1.x; c.yMax = a1.y; | b, c', 'var b = a0; b.setXMin(a1.x); b.setYMin(a1.y); var c = a0; c.setXMax(a1.x); c.setYMax(a1.y) | b, c')
e('RectInt.position', 'recti v2i', 'var b = a0; b.min = a1; var c = a0; c.max = a1; var f = a0; f.position = a1; var h = a0; h.size = a1; | b, c, f, h',
  'var b = a0; b.setMin(a1); var c = a0; c.setMax(a1); var f = a0; f.setPosition(a1); var h = a0; h.setSize(a1) | b, c, f, h')
e('RectInt.SetMinMax', 'v2i v2i', 'var b = new RectInt(); b.SetMinMax(a0, a1); | b', 'var b = RectInt {}; b.SetMinMax(a0, a1) | b')
one('RectInt.Contains', 'recti v2i', 'a0.Contains(a1), a0.Contains(a0.position)')
one('RectInt.Overlaps', 'recti recti', 'a0.Overlaps(a1), a0.Overlaps(a0)')
one('RectInt.ClampToBounds', 'recti recti', 'var b = a0; b.ClampToBounds(a1); | b')
e('RectInt.op_Equality', 'recti recti', 'a0 == a1, a0 == a0, a0 != a1, a0.Equals(a1), a0.Equals(a0)', 'RectInt.op_Equality(a0, a1), RectInt.op_Equality(a0, a0), RectInt.op_Inequality(a0, a1), a0.Equals(a1), a0.Equals(a0)')
one('RectInt.ToString', 'recti', 'a0.ToString(), a0.ToString("D2")')
e('RectInt.allPositionsWithin', 'v2i v2i', 'var b = new RectInt(a0, new Vector2Int(a1.x % 5, a1.y % 5)); var list = new List<Vector2Int>(); foreach (var p in b.allPositionsWithin) list.Add(p); | list',
  'var b = RectInt.new__Vector2Int_Vector2Int(a0, Vector2Int.new(a1.x % 5i32, a1.y % 5i32)); var walk = b.allPositionsWithin(); var list: Vec<Vector2Int> = Vec.new(); while walk.MoveNext() { list.push(walk.Current()) } | *list')
e('RangeInt.new', 'i i', 'var v = new RangeInt(a0, a1); | v.start, v.length, v.end', 'var v = RangeInt.new(a0, a1) | v.start, v.length, v.end()')
e('RectOffset.new', 'i i i i rect', 'var o = new RectOffset(a0, a1, a2, a3); var z = new RectOffset(); | o.left, o.right, o.top, o.bottom, o.horizontal, o.vertical, o.Add(a4), o.Remove(a4), o.ToString(), z.ToString()',
  'var o = RectOffset.new(a0, a1, a2, a3); var z = RectOffset.new() | o.left(), o.right(), o.top(), o.bottom(), o.horizontal(), o.vertical(), o.Add(a4), o.Remove(a4), o.ToString(), z.ToString()')
e('RectOffset.left', 'i i i i', 'var o = new RectOffset(); o.left = a0; o.right = a1; o.top = a2; o.bottom = a3; var other = o; other.left += 1; | o.ToString()',
  'var o = RectOffset.new(); o.setLeft(a0); o.setRight(a1); o.setTop(a2); o.setBottom(a3); var other = o; other.setLeft(other.left() + 1i32) | o.ToString()')

// ---------- Ray, Ray2D, Pose ----------
e('Ray.new', 'v3 v3 f v3', 'var r = new Ray(a0, a1); var q = r; q.direction = a3; q.origin = a3; | r, r.origin, r.direction, r.GetPoint(a2), q, r.ToString()', 'var r = Ray.new(a0, a1); var q = r; q.setDirection(a3); q.origin = a3 | r, r.origin, r.direction(), r.GetPoint(a2), q, r.ToString()')
e('Ray2D.new', 'v2 v2 f v2', 'var r = new Ray2D(a0, a1); var q = r; q.direction = a3; q.origin = a3; | r, r.origin, r.direction, r.GetPoint(a2), q, r.ToString()', 'var r = Ray2D.new(a0, a1); var q = r; q.setDirection(a3); q.origin = a3 | r, r.origin, r.direction(), r.GetPoint(a2), q, r.ToString()')
e('Pose.new', 'pose pose', 'var p = new Pose(a0.position, a0.rotation); | p, p.forward, p.right, p.up, a0.GetTransformedBy(a1), Pose.identity', 'var p = Pose.new(a0.position, a0.rotation) | p, p.forward(), p.right(), p.up(), a0.GetTransformedBy(a1), Pose.identity()')
e('Pose.op_Equality', 'pose pose', 'a0 == a1, a0 == a0, a0 != a1, a0.Equals(a1), a0.Equals(a0)', 'Pose.op_Equality(a0, a1), Pose.op_Equality(a0, a0), Pose.op_Inequality(a0, a1), a0.Equals(a1), a0.Equals(a0)')
one('Pose.ToString', 'pose', 'a0.ToString(), a0.ToString("F1")')

// ---------- Plane, GeometryUtility, LineUtility ----------
e('Plane.new', 'v3 v3 f v3', 'var a = new Plane(a0, a1); var b = new Plane(a0, a2); var c = new Plane(a0, a1, a3); | a, b, c', 'var a = Plane.new(a0, a1); var b = Plane.new__Vector3_Single(a0, a2); var c = Plane.new__Vector3_Vector3_Vector3(a0, a1, a3) | a, b, c')
e('Plane.SetNormalAndPosition', 'plane v3 v3 v3', 'var a = a0; a.SetNormalAndPosition(a1, a2); var b = a0; b.Set3Points(a1, a2, a3); var c = a0; c.normal = a1; c.distance = 2; | a, b, c',
  'var a = a0; a.SetNormalAndPosition(a1, a2); var b = a0; b.Set3Points(a1, a2, a3); var c = a0; c.normal = a1; c.distance = 2.0 | a, b, c')
e('Plane.Flip', 'plane v3', 'var a = a0; a.Flip(); var b = a0; b.Translate(a1); | a0.flipped, a, b, Plane.Translate(a0, a1)', 'var a = a0; a.Flip(); var b = a0; b.Translate(a1) | a0.flipped(), a, b, Plane.Translate__Plane_Vector3(a0, a1)')
one('Plane.GetDistanceToPoint', 'plane v3 v3', 'a0.GetDistanceToPoint(a1), a0.ClosestPointOnPlane(a1), a0.GetSide(a1), a0.SameSide(a1, a2)')
e('Plane.Raycast', 'plane ray', 'float d; var hit = a0.Raycast(a1, out d); | hit, d', 'var d = 0.0f32; var hit = a0.Raycast(a1, mut d) | hit, d')
e('Plane.op_Equality', 'plane plane', 'a0 == a1, a0 == a0, a0 != a1, a0.Equals(a1), a0.Equals(a0)', 'Plane.op_Equality(a0, a1), Plane.op_Equality(a0, a0), Plane.op_Inequality(a0, a1), a0.Equals(a1), a0.Equals(a0)')
one('Plane.ToString', 'plane', 'a0.ToString(), a0.ToString("F1")')
// Unity throws for no positions, and so does this engine.
e('GeometryUtility.CalculateBounds', 'v3s m', 'a0.Length == 0 ? new Bounds() : GeometryUtility.CalculateBounds(a0, a1)', 'if a0.len() == 0 { Bounds {} } else { GeometryUtility.CalculateBounds(a0, a1) }')
e('GeometryUtility.CalculateFrustumPlanes', 'f f f f p p', 'var m = Matrix4x4.Frustum(a0, a1, a2, a3, a4, a4 + a5); var p = GeometryUtility.CalculateFrustumPlanes(m); var q = new Plane[6]; GeometryUtility.CalculateFrustumPlanes(m, q); | p[0], p[1], p[2], p[3], p[4], p[5], q[0], q[5]',
  'var m = Matrix4x4.Frustum(a0, a1, a2, a3, a4, a4 + a5); var p = GeometryUtility.CalculateFrustumPlanes__Matrix4x4(m); var q: Vec<Plane> = Vec.filled(6, Plane {}); GeometryUtility.CalculateFrustumPlanes__Matrix4x4_PlaneArray(m, mut q) | p[0], p[1], p[2], p[3], p[4], p[5], q[0], q[5]')
e('GeometryUtility.TestPlanesAABB', 'm bounds', 'var p = GeometryUtility.CalculateFrustumPlanes(a0); var near = new Bounds(a1.center * 0.1f, a1.size); | GeometryUtility.TestPlanesAABB(p, a1), GeometryUtility.TestPlanesAABB(p, near)',
  'var p = GeometryUtility.CalculateFrustumPlanes__Matrix4x4(a0); var near = Bounds.new(Vector3.op_Multiply(a1.center, 0.1), a1.size()) | GeometryUtility.TestPlanesAABB(p, a1), GeometryUtility.TestPlanesAABB(p, near)')
e('GeometryUtility.TryCreatePlaneFromPolygon', 'v3s', 'Plane plane; var ok = GeometryUtility.TryCreatePlaneFromPolygon(a0, out plane); | ok, plane', 'var plane = Plane {}; var ok = GeometryUtility.TryCreatePlaneFromPolygon(a0, mut plane) | ok, plane')
e('LineUtility.Simplify', 'v3s p', 'var kept = new List<int>(); LineUtility.Simplify(new List<Vector3>(a0), a1, kept); var points = new List<Vector3>(); LineUtility.Simplify(new List<Vector3>(a0), a1, points); | kept, points',
  'var kept: Vec<i32> = Vec.new(); LineUtility.Simplify(a0, a1, mut kept); var points: Vec<Vector3> = Vec.new(); LineUtility.Simplify__Vector3List_Vector3List(a0, a1, mut points) | *kept, *points')
e('LineUtility.Simplify#flat', 'v2s p', 'var kept = new List<int>(); LineUtility.Simplify(new List<Vector2>(a0), a1, kept); var points = new List<Vector2>(); LineUtility.Simplify(new List<Vector2>(a0), a1, points); | kept, points',
  'var kept: Vec<i32> = Vec.new(); LineUtility.Simplify__Vector2List_Int32List(a0, a1, mut kept); var points: Vec<Vector2> = Vec.new(); LineUtility.Simplify__Vector2List_Vector2List(a0, a1, mut points) | *kept, *points')

// Long outputs of one input: the golden key, and the function of sequences.blood that replays it.
export const sequences = [
  ['Random.value', 'randomValue'], ['Random.Range', 'randomRange'], ['Random.Range#int', 'randomRangeInt'], ['Random.Range#edges', 'randomRangeEdges'],
  ['Random.insideUnitSphere', 'randomInsideUnitSphere'], ['Random.rotation', 'randomRotation'], ['Random.ColorHSV', 'randomColorHSV'], ['Random.ColorHSV#ranges', 'randomColorRanges'],
  ['Random.onUnitSphere', 'randomOnUnitSphere'], ['Random.insideUnitCircle', 'randomInsideUnitCircle'], ['Random.onUnitCircle', 'randomOnUnitCircle'],
  ['Random.rotationUniform', 'randomRotationUniform'], ['Random.state', 'randomState'],
  ['AnimationCurve.Evaluate', 'curveEvaluate'], ['AnimationCurve.keys', 'curveKeys'], ['Gradient.Evaluate', 'gradientEvaluate'], ['Gradient.keys', 'gradientKeys'], ['Pose.GetTransformedBy', 'poseTransform'],
  ['AnimationCurve.AddKey', 'curveEdits'], ['Gradient.SetKeys', 'gradientEdits']
]

export default s
