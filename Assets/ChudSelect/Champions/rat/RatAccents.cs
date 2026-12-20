using UnityEngine;
using UnityEngine.Rendering;

namespace ChudSelect
{
    // Sample after TrainingPlayer.LateUpdate. All state is visual and local.
    internal sealed class RatAccents
    {
        readonly TrainingPlayer player;
        readonly float east;
        readonly ParticleSystem leaves, sparks;
        readonly Transform[] rear = new Transform[2];
        readonly bool[] airborne = new bool[2];
        readonly System.Random rng = new System.Random(3817);
        RatCombat last;
        Transform cig;
        Vector3 previous;
        float nextCoal;
        int hits, swing;

        public RatAccents(TrainingPlayer player,float east)
        {
            this.player = player;
            this.east = east;
            var shader = Resources.Load<Shader>("DanielHarbour/Flecks");
            if (!shader || !shader.isSupported) return;
            var bones = player.model.GetComponentsInChildren<Transform>(true);
            rear[0] = System.Array.Find(bones, b => b.name == "RearLPaw");
            rear[1] = System.Array.Find(bones, b => b.name == "RearRPaw");
            leaves = Make(shader, true);
            sparks = Make(shader, false);
        }

        ParticleSystem Make(Shader shader, bool leaf)
        {
            var p = new GameObject(leaf ? "Paw • autumn litter" : "Glancing sparks").AddComponent<ParticleSystem>();
            p.transform.SetParent(player.transform, false);
            p.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = p.main;
            main.playOnAwake = false;
            main.maxParticles = leaf ? 40 : 32;
            main.gravityModifier = leaf ? .66f : .4f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var rate = p.emission;
            rate.enabled = false;
            var shape = p.shape;
            shape.enabled = false;
            var tint = p.colorOverLifetime;
            tint.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0),
                new GradientColorKey(leaf ? new Color(.68f,.63f,.49f) : new Color(1,.22f,.04f), 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.94f, leaf ? .63f : .22f),
                    new GradientAlphaKey(0, 1) });
            tint.color = gradient;
            var renderer = p.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(shader);
            mat.SetFloat("_Leaf", leaf ? 1 : 0);
            CombatArt.Bind(mat);
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortMode = ParticleSystemSortMode.Distance;
            if (leaf)
            {
                var spin = p.rotationOverLifetime;
                spin.enabled = true;
                spin.z = new ParticleSystem.MinMaxCurve(-11, 11);
            }
            else
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = .041f;
                renderer.lengthScale = 1.22f;
            }
            p.Play(false);
            return p;
        }

        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

        void Emit(ParticleSystem system, Vector3 from, Vector3 velocity, Color color, float size, float duration)
        {
            system.Emit(new ParticleSystem.EmitParams {
                position = from, velocity = velocity, startColor = color,
                startSize = size, startLifetime = duration, rotation = system == leaves ? R(0,360) : 0
            }, 1);
        }

        void Glance(RatCombat k)
        {
            // The existing radial burst owns the hit centre. Skim across the near rim.
            var target = k.Targets[0];
            var point = new Vector3(target.Position.x, 1.33f + target.Height, target.Position.y);
            var side = player.transform.right;
            int d = player.SwingDirection;
            float sign = d == 0 || d == 3 ? 1 : -1;
            var slope = d == 0 || d == 1 ? 1 : -1;
            point += side * (.35f * sign) - player.transform.forward * .2f;
            for (int i = 0; i < 5; i++)
            {
                var velocity = side * (sign * R(2,6)) + Vector3.up * (slope * R(.48f,2.5f))
                    - player.transform.forward * R(.15f,1.4f);
                Emit(sparks, point, velocity, k.Lit ? new Color(1,.36f,.06f) : new Color(1,.75f,.33f),
                    R(.041f,.077f), R(.11f,.24f));
            }
        }

        void Footfalls(RatCombat k, Vector3 travel)
        {
            bool running = k.Sprinting && !k.Invincible && k.Jump <= 0 && k.Erupt <= 0;
            for (int i = 0; i < 2; i++)
            {
                if (!rear[i] || !running) { airborne[i] = false; continue; }
                var point = rear[i].position;
                float height = point.y - player.transform.position.y;
                if (height > .202f) airborne[i] = true;
                if (!airborne[i] || height > .148f) continue;
                airborne[i] = false;
                // Approximate the worn paths from the Fallow ground bake.
                float trail = Mathf.Min(Mathf.Abs(east * point.x - 1.45f * Mathf.Sin(.33f * point.z)),
                    Mathf.Abs(new Vector2(point.x, point.z).magnitude - 11 - .7f * Mathf.Sin(east*point.x*.6f)) + .42f);
                trail = Mathf.Min(trail, Mathf.Abs(point.z + 2.2f + .88f * Mathf.Sin(.5f * east * point.x)) + .7f);
                if (trail < .98f) continue;
                point.y = .052f;
                for (int j = 0; j < 3; j++)
                {
                    float lift = R(1.08f,2.03f);
                    var v = Vector3.up * lift - travel * R(.38f,1.75f)
                        + player.transform.right * ((i == 0 ? -1 : 1) * R(.27f,1.31f));
                    var hue = Color.Lerp(new Color(.42f,.16f,.028f), new Color(.99f,.68f,.18f), R(0,1));
                    Emit(leaves, point, v, hue, R(.11f,.24f), .59f * lift / 2);
                }
            }
        }

        public void Sample()
        {
            var k = player.Kit;
            if (!sparks || k == null) return;
            var position = player.transform.position;
            if (last != k)
            {
                last = k;
                hits = swing = 0;
                airborne[0] = airborne[1] = false;
                previous = position;
                nextCoal = 0;
                sparks.Clear(false);
                leaves.Clear(false);
            }
            if (k.SwingIndex != swing && k.Hits > hits && k.LastSkill == "Slash" && k.Targets.Length > 0)
                Glance(k);
            swing = k.SwingIndex;
            hits = k.Hits;

            var n = k.N;
            if ((n.Drag > 0 || n.Exhale > .72f) && !k.Invincible && Time.time >= nextCoal)
            {
                if (!cig) cig = player.transform.Find("Small Cig");
                nextCoal = Time.time + R(.048f,.086f);
                if (cig && cig.gameObject.activeInHierarchy && cig.childCount >= 6 &&
                    cig.GetChild(5).gameObject.activeSelf)
                {
                    var tip = cig.TransformPoint(Vector3.forward * .485f);
                    var drift = new Vector3(R(.08f,.59f), R(.42f,1.13f), R(-.17f,.21f));
                    Emit(sparks, tip, drift, new Color(1,.43f,.075f), R(.022f,.044f), R(.17f,.31f));
                }
            }
            var delta = position - previous;
            previous = position;
            delta.y = 0;
            Footfalls(k, delta.normalized);
        }

        static void Release(ParticleSystem p)
        {
            if (!p) return;
            Object.Destroy(p.GetComponent<ParticleSystemRenderer>().sharedMaterial);
            Object.Destroy(p.gameObject);
        }

        public void Dispose()
        {
            Release(sparks);
            Release(leaves);
        }
    }
}
