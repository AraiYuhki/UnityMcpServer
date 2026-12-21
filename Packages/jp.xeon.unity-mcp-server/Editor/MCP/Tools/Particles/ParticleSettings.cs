using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Setters = System.Collections.Generic.Dictionary<string, System.Action<Newtonsoft.Json.Linq.JToken>>;

namespace UnityMcp.Tools.Particles
{
    /// <summary>
    /// ParticleSystem の設定を、モジュールごとの分かりやすい名前で変更する。
    /// モジュールに true / false を渡すと、有効・無効だけを切り替える。
    /// </summary>
    internal static class ParticleSettings
    {
        private static readonly Dictionary<string, Action<ParticleSystem, JToken>> Sections = new()
        {
            ["main"] = ApplyMain,
            ["emission"] = ApplyEmission,
            ["shape"] = ApplyShape,
            ["velocityOverLifetime"] = ApplyVelocity,
            ["sizeOverLifetime"] = ApplySize,
            ["colorOverLifetime"] = ApplyColor,
            ["rotationOverLifetime"] = ApplyRotation,
            ["noise"] = ApplyNoise,
            ["collision"] = ApplyCollision,
            ["trails"] = ApplyTrails,
            ["textureSheet"] = ApplyTextureSheet,
            ["renderer"] = ApplyRenderer
        };

        public static IEnumerable<string> SectionNames => Sections.Keys;

        public static void Apply(ParticleSystem particles, string section, JToken value)
        {
            Sections[section](particles, value);
        }

        private static void ApplyMain(ParticleSystem particles, JToken token)
        {
            var main = particles.main;
            ParticleValues.Apply("main", token, new Setters
            {
                ["duration"] = v => main.duration = v.Value<float>(),
                ["loop"] = v => main.loop = v.Value<bool>(),
                ["prewarm"] = v => main.prewarm = v.Value<bool>(),
                ["playOnAwake"] = v => main.playOnAwake = v.Value<bool>(),
                ["startDelay"] = v => main.startDelay = ParticleValues.ReadCurve(v),
                ["lifetime"] = v => main.startLifetime = ParticleValues.ReadCurve(v),
                ["speed"] = v => main.startSpeed = ParticleValues.ReadCurve(v),
                ["size"] = v => main.startSize = ParticleValues.ReadCurve(v),
                ["rotation"] = v => main.startRotation = ParticleValues.ReadCurve(v, Mathf.Deg2Rad),
                ["color"] = v => main.startColor = ParticleValues.ReadGradient(v),
                ["gravity"] = v => main.gravityModifier = ParticleValues.ReadCurve(v),
                ["maxParticles"] = v => main.maxParticles = v.Value<int>(),
                ["simulationSpace"] = v => main.simulationSpace = ParticleValues.ReadEnum<ParticleSystemSimulationSpace>(v),
                ["simulationSpeed"] = v => main.simulationSpeed = v.Value<float>(),
                ["stopAction"] = v => main.stopAction = ParticleValues.ReadEnum<ParticleSystemStopAction>(v)
            });
        }

        private static void ApplyEmission(ParticleSystem particles, JToken token)
        {
            var emission = particles.emission;
            if (!HasSettings(token, enabled => emission.enabled = enabled))
            {
                return;
            }

            ParticleValues.Apply("emission", token, new Setters
            {
                ["rate"] = v => emission.rateOverTime = ParticleValues.ReadCurve(v),
                ["rateOverDistance"] = v => emission.rateOverDistance = ParticleValues.ReadCurve(v),
                ["bursts"] = v => emission.SetBursts(v.Select(ReadBurst).ToArray())
            });
        }

        private static ParticleSystem.Burst ReadBurst(JToken token)
        {
            var burst = new ParticleSystem.Burst(0f, 30);
            ParticleValues.Apply("burst", token, new Setters
            {
                ["time"] = v => burst.time = v.Value<float>(),
                ["count"] = v => burst.count = ParticleValues.ReadCurve(v),
                ["cycles"] = v => burst.cycleCount = v.Value<int>(),
                ["interval"] = v => burst.repeatInterval = v.Value<float>(),
                ["probability"] = v => burst.probability = v.Value<float>()
            });
            return burst;
        }

        private static void ApplyShape(ParticleSystem particles, JToken token)
        {
            var shape = particles.shape;
            if (!HasSettings(token, enabled => shape.enabled = enabled))
            {
                return;
            }

            ParticleValues.Apply("shape", token, new Setters
            {
                ["type"] = v => shape.shapeType = ParticleValues.ReadEnum<ParticleSystemShapeType>(v),
                ["radius"] = v => shape.radius = v.Value<float>(),
                ["radiusThickness"] = v => shape.radiusThickness = v.Value<float>(),
                ["angle"] = v => shape.angle = v.Value<float>(),
                ["arc"] = v => shape.arc = v.Value<float>(),
                ["position"] = v => shape.position = ParticleValues.ReadVector(v, shape.position),
                ["rotation"] = v => shape.rotation = ParticleValues.ReadVector(v, shape.rotation),
                ["scale"] = v => shape.scale = ParticleValues.ReadVector(v, shape.scale)
            });
        }

        private static void ApplyVelocity(ParticleSystem particles, JToken token)
        {
            var velocity = particles.velocityOverLifetime;
            if (!HasSettings(token, enabled => velocity.enabled = enabled))
            {
                return;
            }

            var given = new List<ParticleSystem.MinMaxCurve>();
            ParticleValues.Apply("velocityOverLifetime", token, new Setters
            {
                ["x"] = v => given.Add(velocity.x = ParticleValues.ReadCurve(v)),
                ["y"] = v => given.Add(velocity.y = ParticleValues.ReadCurve(v)),
                ["z"] = v => given.Add(velocity.z = ParticleValues.ReadCurve(v)),
                ["space"] = v => velocity.space = ParticleValues.ReadEnum<ParticleSystemSimulationSpace>(v)
            });
            if (given.Count == 0)
            {
                return;
            }

            var mode = given[0].mode;
            if (given.Any(curve => curve.mode != mode))
            {
                throw new InvalidOperationException("velocityOverLifetime x, y and z must all be numbers, all [min,max] or all curves.");
            }

            // 3つの軸は同じ種類の値でないと Unity がエラーにするため、省いた軸の種類が違えば0にして揃える
            velocity.x = MatchMode(velocity.x, mode);
            velocity.y = MatchMode(velocity.y, mode);
            velocity.z = MatchMode(velocity.z, mode);
        }

        private static ParticleSystem.MinMaxCurve MatchMode(ParticleSystem.MinMaxCurve curve, ParticleSystemCurveMode mode)
        {
            if (curve.mode == mode)
            {
                return curve;
            }

            return mode switch
            {
                ParticleSystemCurveMode.Curve => new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 0f)),
                ParticleSystemCurveMode.TwoConstants => new ParticleSystem.MinMaxCurve(0f, 0f),
                _ => new ParticleSystem.MinMaxCurve(0f)
            };
        }

        private static void ApplySize(ParticleSystem particles, JToken token)
        {
            var size = particles.sizeOverLifetime;
            if (HasSettings(token, enabled => size.enabled = enabled))
            {
                size.size = ParticleValues.ReadCurve(token);
            }
        }

        private static void ApplyColor(ParticleSystem particles, JToken token)
        {
            var color = particles.colorOverLifetime;
            if (HasSettings(token, enabled => color.enabled = enabled))
            {
                color.color = ParticleValues.ReadGradient(token);
            }
        }

        private static void ApplyRotation(ParticleSystem particles, JToken token)
        {
            var rotation = particles.rotationOverLifetime;
            if (HasSettings(token, enabled => rotation.enabled = enabled))
            {
                rotation.z = ParticleValues.ReadCurve(token, Mathf.Deg2Rad);
            }
        }

        private static void ApplyNoise(ParticleSystem particles, JToken token)
        {
            var noise = particles.noise;
            if (!HasSettings(token, enabled => noise.enabled = enabled))
            {
                return;
            }

            ParticleValues.Apply("noise", token, new Setters
            {
                ["strength"] = v => noise.strength = ParticleValues.ReadCurve(v),
                ["frequency"] = v => noise.frequency = v.Value<float>(),
                ["scrollSpeed"] = v => noise.scrollSpeed = ParticleValues.ReadCurve(v),
                ["octaves"] = v => noise.octaveCount = v.Value<int>()
            });
        }

        private static void ApplyCollision(ParticleSystem particles, JToken token)
        {
            var collision = particles.collision;
            if (!HasSettings(token, enabled => collision.enabled = enabled))
            {
                return;
            }

            // 既定の Planes は、平面を別に指定しないと何にも当たらない
            collision.type = ParticleSystemCollisionType.World;
            ParticleValues.Apply("collision", token, new Setters
            {
                ["mode"] = v => collision.mode = ParticleValues.ReadEnum<ParticleSystemCollisionMode>(v),
                ["bounce"] = v => collision.bounce = ParticleValues.ReadCurve(v),
                ["dampen"] = v => collision.dampen = ParticleValues.ReadCurve(v),
                ["lifetimeLoss"] = v => collision.lifetimeLoss = ParticleValues.ReadCurve(v),
                ["sendMessages"] = v => collision.sendCollisionMessages = v.Value<bool>()
            });
        }

        private static void ApplyTrails(ParticleSystem particles, JToken token)
        {
            var trails = particles.trails;
            var hasSettings = HasSettings(token, enabled => trails.enabled = enabled);
            if (hasSettings)
            {
                ParticleValues.Apply("trails", token, new Setters
                {
                    ["ratio"] = v => trails.ratio = v.Value<float>(),
                    ["lifetime"] = v => trails.lifetime = ParticleValues.ReadCurve(v),
                    ["width"] = v => trails.widthOverTrail = ParticleValues.ReadCurve(v),
                    ["color"] = v => trails.colorOverTrail = ParticleValues.ReadGradient(v)
                });
            }

            // 素材が無いとマゼンタで描かれる
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            if (trails.enabled && renderer.trailMaterial == null)
            {
                renderer.trailMaterial = renderer.sharedMaterial;
            }
        }

        private static void ApplyTextureSheet(ParticleSystem particles, JToken token)
        {
            var sheet = particles.textureSheetAnimation;
            if (!HasSettings(token, enabled => sheet.enabled = enabled))
            {
                return;
            }

            ParticleValues.Apply("textureSheet", token, new Setters
            {
                ["tilesX"] = v => sheet.numTilesX = v.Value<int>(),
                ["tilesY"] = v => sheet.numTilesY = v.Value<int>(),
                ["cycles"] = v => sheet.cycleCount = v.Value<int>()
            });
        }

        private static void ApplyRenderer(ParticleSystem particles, JToken token)
        {
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            if (!HasSettings(token, enabled => renderer.enabled = enabled))
            {
                return;
            }

            ParticleValues.Apply("renderer", token, new Setters
            {
                ["mode"] = v => renderer.renderMode = ParticleValues.ReadEnum<ParticleSystemRenderMode>(v),
                ["material"] = v => renderer.sharedMaterial = LoadMaterial(v.Value<string>()),
                ["trailMaterial"] = v => renderer.trailMaterial = LoadMaterial(v.Value<string>()),
                ["lengthScale"] = v => renderer.lengthScale = v.Value<float>(),
                ["velocityScale"] = v => renderer.velocityScale = v.Value<float>(),
                ["sortingLayer"] = v => renderer.sortingLayerName = v.Value<string>(),
                ["sortingOrder"] = v => renderer.sortingOrder = v.Value<int>()
            });
        }

        private static UnityEngine.Material LoadMaterial(string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
            return material != null ? material : throw new InvalidOperationException($"Material not found: '{path}'");
        }

        /// <summary>有効・無効を反映し、続けて読む設定があるかを返す</summary>
        private static bool HasSettings(JToken token, Action<bool> setEnabled)
        {
            var isToggle = token.Type == JTokenType.Boolean;
            setEnabled(!isToggle || token.Value<bool>());
            return !isToggle;
        }
    }
}
