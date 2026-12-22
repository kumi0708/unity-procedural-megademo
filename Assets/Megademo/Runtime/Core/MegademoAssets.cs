using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Megademo
{
    /// Code-generated index of every shader / compute / audio asset so the Player includes them.
    public sealed class MegademoAssets : ScriptableObject
    {
        public Shader[] shaders;
        public ComputeShader[] computes;
        public AudioClip music;
        public ThemeStyleSheet panelTheme;

        public Shader GetShader(string name)
        {
            foreach (var s in shaders) if (s && s.name == name) return s;
            throw new KeyNotFoundException("Shader not in library: " + name);
        }
        public ComputeShader GetCompute(string name)
        {
            foreach (var s in computes) if (s && s.name == name) return s;
            throw new KeyNotFoundException("Compute shader not in library: " + name);
        }
        public Material NewMaterial(string shader) => new Material(GetShader(shader)) { hideFlags = HideFlags.HideAndDontSave, name = shader };
    }
}
