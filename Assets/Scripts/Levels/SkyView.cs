using UnityEngine;

namespace BlackHoleGame
{
    // Paints the sky with the theme of the current level. In the menu it keeps the default colours.
    public sealed class SkyView : MonoBehaviour
    {
        private static readonly int deepId = Shader.PropertyToID("_Deep");
        private static readonly int nebulaAId = Shader.PropertyToID("_NebulaA");
        private static readonly int nebulaBId = Shader.PropertyToID("_NebulaB");
        private static readonly int nebulaIntensityId = Shader.PropertyToID("_NebulaIntensity");
        private static readonly int seedId = Shader.PropertyToID("_Seed");
        private static readonly int scrollSpeedId = Shader.PropertyToID("_ScrollSpeed");

        [SerializeField] private Renderer background;
        [SerializeField] private ParticleSystem starfield;

        private void Start()
        {
            if (GameSession.Instance != null) Apply(GameSession.Instance.Level.theme);
        }

        private void Apply(SpaceTheme theme)
        {
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetColor(deepId, theme.deep);
            block.SetColor(nebulaAId, theme.nebulaA);
            block.SetColor(nebulaBId, theme.nebulaB);
            block.SetFloat(nebulaIntensityId, theme.nebulaIntensity);
            block.SetFloat(seedId, theme.nebulaSeed);
            block.SetFloat(scrollSpeedId, theme.scrollSpeed);
            background.SetPropertyBlock(block);

            ParticleSystem.MainModule main = starfield.main;
            main.startColor = new ParticleSystem.MinMaxGradient(theme.starColorA, theme.starColorB);
            main.simulationSpeed = theme.starSpeed;

            // Skip a few seconds, so the screen is already full of stars.
            starfield.Clear();
            starfield.Simulate(3f, true, true);
            starfield.Play();
        }
    }
}
