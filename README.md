# PAWPAWGO

Unity (URP) の 2D 視点風 3D プロトタイプです。
**Flashlight で照らした場所だけ、物が見える / 消える** という仕組みを作っています。

デモ用の scene は `Assets/Scenes/Test.unity` です。

---

## 1. Requirements

| Item | Version |
| --- | --- |
| Unity | 6000.3.12f1 (Unity 6.3 LTS) |
| Render Pipeline | Universal Render Pipeline (URP) 17.3.0 |
| Input | Input System 1.19.0 (`Mouse.current` を使用) |
| Plugin | Odin Inspector (`Sirenix.OdinInspector`) |

`ViewCast`, `DynamicFlashlightBeam`, `EnemyLightReaction`, `AutoApplyFOVShader` は Odin Inspector の attribute を使っています。
Odin が無いと compile error になります。

---

## 2. 仕組み (How it works)

### 2.1 全体の流れ

```
Mouse の位置
   |
   v
[ViewCast]  Player と Flashlight を Mouse の方向に回す
   |
   v
[DynamicFlashlightBeam]  毎フレーム Mesh を作る
   |   (Player の足元の円 + 前方の扇形, 壁で短くなる)
   |
   |--> VisualBeam   (見える光の Mesh)
   '--> MaskBeam     (Layer = FOV_Mask, 白い Material)
              |
              v
[FOV_RenderCamera]  真上から MaskBeam だけを撮影
              |
              v
        RT_FOVMask (RenderTexture)
        照らされた場所 = 白, それ以外 = 黒
              |
              v
[FOVMaskProvider]  _FOV_Map と _FOV_WorldToUV を Shader に渡す
              |
              v
[FlashlightRevealURP Shader]  白い場所だけ描画 / 黒い場所は clip で消す
```

### 2.2 Aim (`ViewCast`)

1. Mouse の screen 位置から `Ray` を作り、Flashlight と同じ高さの水平な `Plane` に当てます。
2. 当たった点の方向へ `Quaternion.LookRotation` で向きを決めます。
3. `Quaternion.Slerp` でなめらかに回します (`rotationSpeed`)。
4. 角度の差が `deadzoneAngle` より小さいときは回しません (ぶれ防止)。

### 2.3 Beam Mesh (`DynamicFlashlightBeam`)

`LateUpdate` で、毎フレーム 1 つの `Mesh` を作り直します。

- **Near Circle**: Player の足元の円。半径は `innerRadius`。Player の近くはいつも見えます。
- **Spot Fan**: 前方の扇形。角度は `spotAngle`、長さは `maxDistance`。
- 各頂点ごとに `Physics.Raycast` を撃ち、`obstacleMask` に当たったらそこで止めます。
- `surfaceOffset` で壁から少し下げて、Mesh のちらつきを防ぎます。
- `smoothSpeed` で長さをなめらかに変えます。

同じ `Mesh` を 2 つの `MeshFilter` に入れています。

| Object | Layer | Role |
| --- | --- | --- |
| `VisualBeam` | Default | Player に見える光の Mesh |
| `MaskBeam` | FOV_Mask | Mask 用の白い Mesh (`M_FOVMaskWhite`) |

### 2.4 FOV Mask (`FOV_RenderCamera` + `FOVMaskProvider`)

- `FOV_RenderCamera` は **Orthographic**, 真上向き, `Culling Mask = FOV_Mask` のみです。
- Background は黒。結果は `RT_FOVMask` に書き込まれます。
- `TopDownCameraFollow` が Player の真上 (`Height = 50`) に camera を動かします。
- `FOVMaskProvider` が毎フレーム、次の global 変数を Shader に渡します。
  - `_FOV_Map` : `RT_FOVMask`
  - `_FOV_WorldToUV` : world 座標を RT の UV に変える matrix

### 2.5 Shader (`Custom/FlashlightRevealURP`)

Fragment shader は、次の順番で処理します。

1. `positionWS` に `_FOV_WorldToUV` をかけて UV を出し、`_FOV_Map` の R 値を読む (`maskVal`)。
2. Mouse Circle (2.7) が有効なら、画面上の距離から `cursorMask` を出す。
3. `maskVal = max(maskVal, cursorMask)` (Flashlight か Mouse Circle のどちらかが当たればOK)。
4. `clip(effectiveMask - _Cutoff)` で描画するかどうか決める。

| Property | Meaning |
| --- | --- |
| `_AlphaCutout` | 1 = 効果 ON |
| `_InvertMask = 0` | 照らすと **見える** (Item 用) |
| `_InvertMask = 1` | 照らすと **消える** (Glass 用) |
| `_Cutoff` | どのくらい明るければ「照らされた」とするか |

### 2.6 Wall Shrink (壁に近いときの処理)

`ViewCast.EmitLightBeamAndProcessWall` で、前方に `Physics.SphereCast` を撃ちます。

- 壁までの距離が `wallCancelDistance` 以下なら、扇形を消します (`SetSpotBeamSuppressed(true)`)。
- `originBackOffset` だけ後ろから撃つので、Player が壁に入り込んでも安定します。
- `beamShrinkSpeed` で Spot Light の `range` と Mesh の長さをなめらかに変えます。

### 2.7 Mouse Circle (暗い壁を見るための円)

Flashlight が当たらない壁を Mouse で指すと、その周りに丸い光が出ます。`ViewCast.UpdateScreenCursor` が担当です。

出る条件:

- Mouse の Ray が `wallMask` の Collider に当たる。
- それが Player 自身ではない。
- Player の Near Circle の中の地面ではない。
- Flashlight に照らされていない (`IsPointLitByFlashlight` が false)。

出たときにすること:

- `_CursorScreenUV`, `_CursorScreenRadius`, `_CursorEdgeSoftness`, `_CursorRevealEnabled` を Shader に渡す。
- UI の `Image` (円) を Mouse の位置に動かす。
- `Spot Light` (`virtualCursorLight`) を壁の表面に置く。

### 2.8 Light Reaction (`EnemyLightReaction`)

毎フレーム `DynamicFlashlightBeam.IsInLightArea()` を呼び、照らされたかどうかを調べます。
状態が変わったときに `UnityEvent` を呼びます。

- `OnLitEnter` : 照らされた瞬間
- `OnLitStay` : 照らされている間 (毎フレーム)
- `OnLitExit` : 照らされなくなった瞬間

---

## 3. Test scene の中身

| Object | Layer | Components / Material | Role |
| --- | --- | --- | --- |
| `Main Camera` | Default | `Camera`, `AudioListener` | 通常の camera。`FOV_Mask` Layer は映さない |
| `Directional Light` | Default | `Light` | 全体の光 |
| `Player` (prefab) | Player | `ViewCast` + character scripts | Mouse で向きを決める。`ViewCast` の設定はここ |
| `Player/Input` | - | `PlayerInputReader` など | 入力を読む |
| `Player/Behavior` | - | `AbilityController` など | Move / Pickup などの ability |
| `Player/Locomotion` | - | `CharacterMotor` など | 移動 |
| `Player/Body` | - | Mesh | Player の見た目 |
| `Player/CarrySocket` | - | Transform | 物を持つ位置 |
| `Player/FlashLight` | Default | `Light`, `DynamicFlashlightBeam` | Beam Mesh を作る。子に `VisualBeam` と `MaskBeam` |
| `FOV_RenderCamera` | Default | `Camera` (Orthographic), `FOVMaskProvider`, `TopDownCameraFollow` | `RT_FOVMask` に Mask を描く |
| `Item 1` | Item | `M_Item` (Reveal, `_InvertMask = 0`) | 照らすと見える物 |
| `Item 2` | Item | `M_Item` (Reveal, `_InvertMask = 0`) | Mouse Circle の説明用。円で照らすと見える |
| `Glass` | Item | `M_Grass` (Reveal, `_InvertMask = 1`) | 草地。照らすと **消える** |
| `Tree` | Item | `AutoApplyFOVShader` (子: `Leaves`, `Tank`) | 複数の Mesh をまとめた物。Start で Material を Reveal shader に自動で入れ替える |
| `Emeny` | Enemy | `CapsuleCollider`, `EnemyLightReaction` | 照らされると Console に log が出る (event も使える) |
| `Buliding 1` ~ `5` | Default | `BoxCollider`, `M_Building` | Obstacle (建物)。Beam を止める |
| `Wall` | Default | 子に壁の Mesh | Beam が縮む様子を見る壁 |
| `Ground` | Default | `MeshCollider`, `Ground` | 地面 |
| `Canvas` | UI | `Canvas`, `CanvasScaler`, `GraphicRaycaster` | Mouse Circle 用の Canvas |
| `Canvas/Image` | UI | `Image` | Mouse Circle の本体 (円) |
| `Spot Light` | Default | `Light` (Spot) | `virtualCursorLight`。Mouse Circle と一緒に壁を照らす |
| `EventSystem` | Default | `EventSystem` | UI 用 |

### Layers

| Layer | Use |
| --- | --- |
| `Player` | Player |
| `Item` | Reveal shader を使う物 |
| `FOV_Mask` | `MaskBeam` だけ。`FOV_RenderCamera` だけが映す |
| `Enemy` | `Emeny` |

---

## 4. 主な Inspector の値

| Script | Parameter | Value |
| --- | --- | --- |
| `ViewCast` | Rotation Speed | 12 |
| `ViewCast` | Deadzone Angle | 1 |
| `ViewCast` | Wall Cancel Distance | 6.8 |
| `ViewCast` | Wall Detect Radius | 0.51 |
| `ViewCast` | Beam Shrink Speed | 10 |
| `ViewCast` | Origin Back Offset | 0.3 |
| `ViewCast` | Cursor Light Intensity | 0.1 |
| `DynamicFlashlightBeam` | Max Distance | 50 |
| `DynamicFlashlightBeam` | Inner Arc Radius | 0.5 |
| `DynamicFlashlightBeam` | Spot Angle | 80 |
| `DynamicFlashlightBeam` | Spot Segments | 24 |
| `DynamicFlashlightBeam` | Inner Radius | 2.5 |
| `DynamicFlashlightBeam` | Circle Segments | 16 |
| `DynamicFlashlightBeam` | Surface Offset | 0.05 |
| `DynamicFlashlightBeam` | Smooth Speed | 30 |
| `TopDownCameraFollow` | Height | 50 |

---

## 5. 試し方

1. Unity 6000.3.12f1 で project を開く。
2. `Assets/Scenes/Test.unity` を開く。
3. Play を押して、Mouse を動かす。
4. 確認すること:
   - Flashlight が Mouse の方向を向く。
   - `Item` は照らすと見える。`Glass` は照らすと消える。
   - 壁に近づくと、扇形が小さくなる。
   - 暗い壁を Mouse で指すと、丸い光が出る。

---

## 6. Main files

```
Assets/
  Scenes/Test.unity
  Prefabs/Player.prefab
  Scripts/
    Character/CharacterView/
      ViewCast.cs
      DynamicFlashlightBeam.cs
      EnemyLightReaction.cs
    Material of Light and Reveal/
      Shader/FlashlightRevealURP.shader
      Shader/Shader Script/FOVMaskProvider.cs
      Shader/Shader Script/AutoApplyFOVShader.cs
      Shader/Shader Script/TopDownCameraFollow.cs
  RT_FOVMask.renderTexture
```

---

## 7. Third-party assets

この project は、次の外部 asset を使っています。License は各 asset の規約を確認してください。

- Odin Inspector (`Assets/Plugins/Sirenix`)
- PlayMaker (`Assets/Plugins/PlayMaker`, `Assets/Packages/PlayMaker`)
- vHierarchy (`Assets/Packages/VEditor`)
- Linework (`Packages/dev.ameye.linework`)
