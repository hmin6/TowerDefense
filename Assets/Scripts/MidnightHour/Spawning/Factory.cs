using UnityEngine;

namespace MidnightHour
{
    /// <summary>
    /// Builds towers, enemies and effects. If a def has a modelPrefab it is used,
    /// otherwise a stylised placeholder is assembled from primitives.
    /// </summary>
    public static class Factory
    {
        static readonly Color Dark = new Color(0.07f, 0.07f, 0.09f);

        // ---------------------------------------------------------------- Towers

        public static Tower BuildTower(TowerDef def, int typeIndex, Vector3 groundPos)
        {
            var root = new GameObject(def.displayName);
            root.transform.position = groundPos;
            BuildTowerVisual(def, root.transform, false, out Transform head, out Transform muzzle, out Transform figure);
            var tower = root.AddComponent<Tower>();
            tower.Init(def, typeIndex, head, muzzle, figure);
            Flash.Spawn(groundPos + Vector3.up * 0.5f, def.color, 1.5f, 0.4f);
            return tower;
        }

        public static GameObject BuildTowerGhost(TowerDef def)
        {
            var root = new GameObject("Placement Ghost");
            BuildTowerVisual(def, root.transform, true, out _, out _, out _);
            VisualFactory.StripColliders(root);
            return root;
        }

        static void BuildTowerVisual(TowerDef def, Transform root, bool ghost, out Transform head, out Transform muzzle, out Transform figure)
        {
            float h = Mathf.Max(0.5f, def.height);

            // Plinth, pillar (height = def.height), glowing ring. Always built, so tower heights read at a glance (requirement B).
            VisualFactory.Prim(PrimitiveType.Cylinder, root, new Vector3(0f, 0.1f, 0f), new Vector3(1.4f, 0.1f, 1.4f), Dark);
            VisualFactory.Prim(PrimitiveType.Cylinder, root, new Vector3(0f, h * 0.5f, 0f), new Vector3(0.7f, h * 0.5f, 0.7f),
                               Color.Lerp(Dark, def.color, 0.25f), 0f, keepCollider: true, name: "Pillar");
            VisualFactory.Prim(PrimitiveType.Cylinder, root, new Vector3(0f, h * 0.8f, 0f), new Vector3(0.85f, 0.04f, 0.85f), def.color, 1.5f);
            figure = null;

            if (def.modelPrefab != null)
            {
                // The Persona's figure stands on the pillar and turns (yaw only) to face its target. The aiming head is an
                // invisible pivot at chest height, so arcing shots don't tip the figure over.
                float fh = def.modelHeight > 0f ? def.modelHeight : 1.5f;
                figure = new GameObject("Figure").transform;
                figure.SetParent(root, false);
                figure.localPosition = Vector3.up * h;
                var model = Object.Instantiate(def.modelPrefab, figure);
                Fit(model, fh, def.modelYaw, feetOnPivot: true);
                VisualFactory.StripColliders(model);
                if (!ghost)
                {
                    Tint(model, def.color, def.modelTint);
                    ModelAnimation.Play(model, ArtLibrary.ClipsFor(def.modelPrefab), "Idle", "Stand");
                }
                head = new GameObject("Head").transform;
                head.SetParent(root, false);
                head.localPosition = new Vector3(0f, h + fh * 0.6f, 0f);
                muzzle = VisualFactory.FindDeep(model.transform, "Muzzle");
                if (muzzle == null)
                {
                    muzzle = new GameObject("Muzzle").transform;
                    muzzle.SetParent(head, false);
                    muzzle.localPosition = new Vector3(0f, 0f, 0.55f);
                }
                return;
            }

            head = new GameObject("Head").transform;
            head.SetParent(root, false);
            head.localPosition = new Vector3(0f, h + 0.35f, 0f);
            VisualFactory.Prim(PrimitiveType.Sphere, head, Vector3.zero, Vector3.one * 0.8f, def.color, 0.6f);
            VisualFactory.Prim(PrimitiveType.Cube, head, new Vector3(0f, 0f, 0.5f), new Vector3(0.22f, 0.22f, 0.8f), Dark);
            if (def.ballistic)
                VisualFactory.Prim(PrimitiveType.Cylinder, head, new Vector3(0f, 0f, 0.85f), new Vector3(0.4f, 0.06f, 0.4f), def.color, 1f)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(head, false);
            muzzle.localPosition = new Vector3(0f, 0f, 0.95f);
        }

        // ---------------------------------------------------------------- Enemies

        public static Enemy SpawnEnemy(EnemyDef def, int typeIndex, float startDistance = 0f)
        {
            var path = EnemyPath.Instance;
            if (path == null || def == null) return null;

            GameObject root;
            if (def.modelPrefab != null)
            {
                // The model is centred on the root, like the placeholder shapes, so towers aim at its middle.
                root = new GameObject(def.displayName);
                var model = Object.Instantiate(def.modelPrefab, root.transform);
                Fit(model, def.modelHeight > 0f ? def.modelHeight : PlaceholderHeight(def), def.modelYaw, feetOnPivot: false);
                Tint(model, def.color, def.modelTint);
                AddEyes(root, def);
                ModelAnimation.Play(model, ArtLibrary.ClipsFor(def.modelPrefab),
                                    def.movement == ShadowMovement.Flying ? "Fly" : "Walk", "Run", "Fly", "Move", "Idle");
                if (root.GetComponentInChildren<Collider>() == null)
                {
                    Bounds b = VisualFactory.RendererBounds(root);
                    var cap = root.AddComponent<CapsuleCollider>();
                    cap.center = b.center;
                    cap.height = Mathf.Max(0.5f, b.size.y);
                    cap.radius = Mathf.Max(0.25f, Mathf.Max(b.extents.x, b.extents.z));
                }
            }
            else
            {
                root = GameObject.CreatePrimitive(def.shape);
                root.name = def.displayName;
                root.transform.localScale = def.scale;
                root.GetComponent<Renderer>().sharedMaterial = VisualFactory.Lit(def.color, 0.1f);
                AddMask(root, def);
            }

            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.mass = def.IsBoss ? 50f : 1f;

            var enemy = root.AddComponent<Enemy>();
            enemy.Init(def, typeIndex, path, startDistance);
            if (def.chainEvery > 0f || def.summonEvery > 0f) root.AddComponent<BossAbilities>();
            Flash.Spawn(enemy.AimPoint, new Color(0.6f, 0.2f, 1f), 1.2f, 0.35f);
            return enemy;
        }

        // ---------------------------------------------------------------- Imported models (#20)

        /// <summary>How tall the placeholder shape would be (so an imported model replaces it at the same size).</summary>
        static float PlaceholderHeight(EnemyDef def)
        {
            bool tall = def.shape == PrimitiveType.Capsule || def.shape == PrimitiveType.Cylinder;
            return Mathf.Max(0.3f, def.scale.y * (tall ? 2f : 1f));
        }

        /// <summary>
        /// Scales a model to <paramref name="height"/> meters, turns it by <paramref name="yaw"/>, and places it on its parent:
        /// feet on the parent's pivot (a figure on a pillar) or centred on it (a Shadow, so aim points hit its middle).
        /// </summary>
        static void Fit(GameObject model, float height, float yaw, bool feetOnPivot)
        {
            var t = model.transform;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            t.localScale = Vector3.one;
            t.localPosition = Vector3.zero;
            Bounds b = VisualFactory.RendererBounds(model);
            if (b.size.y > 1e-3f) t.localScale = Vector3.one * (height / b.size.y);
            b = VisualFactory.RendererBounds(model);
            Vector3 pivot = t.parent != null ? t.parent.position : Vector3.zero;
            float y = feetOnPivot ? pivot.y - b.min.y : pivot.y - b.center.y;
            t.position += new Vector3(pivot.x - b.center.x, y, pivot.z - b.center.z);
        }

        static readonly MaterialPropertyBlock tintBlock = new MaterialPropertyBlock();

        /// <summary>Multiplies every material's colour by a tint (keeps textures and per-part colours).</summary>
        static void Tint(GameObject model, Color color, float strength)
        {
            if (strength <= 0f) return;
            Color tint = Color.Lerp(Color.white, color, Mathf.Clamp01(strength));
            tint.a = 1f;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    Color baseColor = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.color : Color.white;
                    r.GetPropertyBlock(tintBlock, i);
                    tintBlock.SetColor("_BaseColor", baseColor * tint);
                    tintBlock.SetColor("_Color", baseColor * tint);
                    r.SetPropertyBlock(tintBlock, i);
                }
            }
        }

        /// <summary>An imported Shadow still wears the white mask whose EYES glow in the colour of its first weakness.</summary>
        static void AddEyes(GameObject root, EnemyDef def)
        {
            Bounds b = VisualFactory.RendererBounds(root);
            Vector3 c = b.center - root.transform.position;
            float w = Mathf.Clamp(b.extents.x * 1.1f, 0.25f, 1.2f);
            var mask = VisualFactory.Prim(PrimitiveType.Cube, root.transform, new Vector3(c.x, c.y + b.extents.y * 0.45f, c.z + b.extents.z + 0.03f),
                                          new Vector3(w, Mathf.Max(0.12f, w * 0.28f), 0.06f), new Color(0.92f, 0.92f, 0.9f), 0f, false, "Mask");
            Color eye = def.IsBoss ? new Color(1f, 0.05f, 0.05f) : ElementInfo.GetColor(def.PrimaryWeakness);
            VisualFactory.Prim(PrimitiveType.Cube, mask.transform, new Vector3(-0.22f, 0.05f, 0.6f), new Vector3(0.18f, 0.45f, 0.5f), eye, 3f);
            VisualFactory.Prim(PrimitiveType.Cube, mask.transform, new Vector3(0.22f, 0.05f, 0.6f), new Vector3(0.18f, 0.45f, 0.5f), eye, 3f);
        }

        /// <summary>White Shadow mask on the front. Its EYES glow in the colour of its first weakness.</summary>
        static void AddMask(GameObject root, EnemyDef def)
        {
            var mf = root.GetComponent<MeshFilter>();
            Vector3 ext = mf != null ? mf.sharedMesh.bounds.extents : Vector3.one * 0.5f;
            float faceY = def.shape == PrimitiveType.Capsule ? ext.y * 0.45f : ext.y * 0.2f;

            var mask = VisualFactory.Prim(PrimitiveType.Cube, root.transform, new Vector3(0f, faceY, ext.z * 0.9f),
                                          new Vector3(ext.x * 1.3f, 0.32f, 0.12f), new Color(0.92f, 0.92f, 0.9f), 0f, false, "Mask");
            Color eye = def.IsBoss ? new Color(1f, 0.05f, 0.05f) : ElementInfo.GetColor(def.PrimaryWeakness);
            VisualFactory.Prim(PrimitiveType.Cube, mask.transform, new Vector3(-0.22f, 0.05f, 0.6f), new Vector3(0.18f, 0.4f, 0.4f), eye, 3f);
            VisualFactory.Prim(PrimitiveType.Cube, mask.transform, new Vector3(0.22f, 0.05f, 0.6f), new Vector3(0.18f, 0.4f, 0.4f), eye, 3f);

            if (def.IsBoss)
            {
                // The Jailer (STORY.md §4): a hulking figure wrapped in chains and padlocks.
                Color chain = new Color(0.42f, 0.4f, 0.36f), lockGold = new Color(0.85f, 0.66f, 0.24f);
                for (int i = 0; i < 4; i++)
                    VisualFactory.Prim(PrimitiveType.Cylinder, root.transform, new Vector3(0f, -0.7f + i * 0.42f, 0f),
                                       new Vector3(1.08f, 0.035f, 1.08f), chain, 0.1f, false, "Chain");
                var cross = VisualFactory.Prim(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.1f, 0.52f), new Vector3(0.09f, 1.5f, 0.06f), chain);
                cross.transform.localRotation = Quaternion.Euler(0f, 0f, 35f);
                var cross2 = VisualFactory.Prim(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.1f, 0.52f), new Vector3(0.09f, 1.5f, 0.06f), chain);
                cross2.transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
                VisualFactory.Prim(PrimitiveType.Cube, root.transform, new Vector3(0f, -0.25f, 0.56f), new Vector3(0.22f, 0.26f, 0.1f), lockGold, 0.6f, false, "Padlock");
                VisualFactory.Prim(PrimitiveType.Cube, root.transform, new Vector3(-0.5f, -0.6f, 0.15f), new Vector3(0.16f, 0.2f, 0.08f), lockGold, 0.6f, false, "Padlock");
                VisualFactory.Prim(PrimitiveType.Cube, root.transform, new Vector3(0.5f, 0.35f, -0.1f), new Vector3(0.16f, 0.2f, 0.08f), lockGold, 0.6f, false, "Padlock");
            }
            else if (def.rank == ShadowRank.Treasure)
            {
                // The Opulent Hand: a gold orb with four grasping fingers.
                for (int i = 0; i < 4; i++)
                {
                    var finger = VisualFactory.Prim(PrimitiveType.Capsule, root.transform, new Vector3(-0.3f + i * 0.2f, 0.55f, 0.1f),
                                                    new Vector3(0.14f, 0.28f, 0.14f), new Color(1f, 0.85f, 0.35f), 0.8f);
                    finger.transform.localRotation = Quaternion.Euler(-15f, 0f, (i - 1.5f) * 12f);
                }
            }
            else if (def.shape == PrimitiveType.Capsule)
            {
                // Knight helmet crest.
                VisualFactory.Prim(PrimitiveType.Cube, root.transform, new Vector3(0f, ext.y * 0.95f, 0f), new Vector3(0.12f, 0.35f, 0.9f), new Color(0.5f, 0.05f, 0.08f));
            }
        }

        // ---------------------------------------------------------------- Effects

        /// <summary>Physics shards that burst out when a Shadow dies.</summary>
        public static void Shatter(Vector3 pos, Color color, int count, float size)
        {
            for (int i = 0; i < count; i++)
            {
                var go = VisualFactory.Prim(PrimitiveType.Cube, null, pos + Random.insideUnitSphere * 0.3f,
                                            Vector3.one * size * Random.Range(0.6f, 1f), Color.Lerp(color, Color.white, 0.15f),
                                            0.4f, keepCollider: true, name: "Debris");
                go.AddComponent<Debris>();
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 0.1f;
                rb.AddExplosionForce(7f, pos - Vector3.up * 0.4f, 2f, 0.6f, ForceMode.VelocityChange);
                rb.AddTorque(Random.insideUnitSphere * 10f, ForceMode.VelocityChange);
                Object.Destroy(go, Random.Range(1.8f, 2.8f));
            }
        }
    }
}
