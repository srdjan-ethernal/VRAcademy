using UnityEngine;

[RequireComponent(typeof(Camera))]
internal sealed class PpeOcclusion : MonoBehaviour
{
    private Camera view;
    private Material effect;

    private void OnEnable()
    {
        view = GetComponent<Camera>();
        var shader = Resources.Load<Shader>("PpeOcclusion");
        if (Screen.width < 650 || shader == null || !shader.isSupported) return;
        view.depthTextureMode |= DepthTextureMode.DepthNormals;
        effect = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
    }

    [ImageEffectOpaque]
    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (effect == null)
        {
            Graphics.Blit(source, destination);
            return;
        }

        var tan = Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * 0.5f);
        effect.SetVector("_PpeProjection", new Vector4(tan * view.aspect, tan, view.farClipPlane, 0));
        Graphics.Blit(source, destination, effect);
    }

    private void OnDisable()
    {
        if (effect == null) return;
        view.depthTextureMode &= ~DepthTextureMode.DepthNormals;
        Destroy(effect);
        effect = null;
    }
}
