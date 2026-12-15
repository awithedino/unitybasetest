using UnityEngine;

namespace Escape.Interaction
{
    /// <summary>
    /// Applies and clears Toony Colors Pro rim highlights via MaterialPropertyBlock.
    /// </summary>
    public sealed class RimHighlighter
    {
        private static readonly int RimColorId = Shader.PropertyToID("_RimColor");

        private readonly Renderer _renderer;
        private readonly Color _color;
        private readonly MaterialPropertyBlock _propBlock = new MaterialPropertyBlock();
        private bool _isHighlighted;

        public RimHighlighter(Renderer renderer, Color color)
        {
            _renderer = renderer;
            _color = color;
        }

        public void SetHighlighted(bool highlighted)
        {
            if (_isHighlighted == highlighted || _renderer == null)
            {
                return;
            }

            _isHighlighted = highlighted;
            if (highlighted)
            {
                _renderer.GetPropertyBlock(_propBlock);
                _propBlock.SetColor(RimColorId, _color);
                _renderer.SetPropertyBlock(_propBlock);
            }
            else
            {
                _propBlock.Clear();
                _renderer.SetPropertyBlock(_propBlock);
            }
        }
    }
}
