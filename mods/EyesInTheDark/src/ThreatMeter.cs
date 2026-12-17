using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.HUD;
using Awaken.TG.Main.Heroes.HUD.Bars;
using Awaken.TG.Main.Heroes.HUD.HeroBars;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EyesInTheDark
{
    internal sealed class ThreatMeterController
    {
        public const string DefaultPurpleColorText = "#1F003F";
        public const string DefaultOrangeColorText = "#3F1F00";
        public const string DefaultPurpleRedColorText = "#320000";
        public const string DefaultOrangeRedColorText = "#320000";
        private const float ReferenceScreenHeight = 1440f;
        private const float BrightnessScale = 3.0f;
        private const string AnimatedBarShaderName =
            "Shader Graphs/VFX_UI";
        private const string NativeBarsShaderName = "TG/Canvas/ProgressBar/HeroBars";
        private const string NativeForegroundProperty =
            "_SampleTexture2D_323d3133fabf499c9a149ff366cd9cb6_Texture_1_Texture2D";
        private const string NativeBackgroundProperty =
            "_SampleTexture2D_1f7956f3552c4197b32cf3b4b75672a3_Texture_1_Texture2D";
        private static readonly int AnimatedBarSpeedId =
            Shader.PropertyToID("_Speed");
        private static readonly int AnimatedBarColorId =
            Shader.PropertyToID("_Color");

        private readonly ManualLogSource _log;
        private readonly List<Material> _ownedAnimationMaterials =
            new List<Material>();
        private readonly FieldInfo _barsImageField = AccessTools.Field(
            typeof(VCHeroBars),
            "barsImage");
        private VHeroHUD _heroHud;
        private RectTransform _sourceBars;
        private readonly Vector3[] _resourceCorners = new Vector3[4];
        private GameObject _root;
        private Image _bar;
        private Image _glow;
        private Image _animation;
        private Image[] _bars;
        private Texture2D _ownedNeutralTexture;
        private Sprite _ownedNeutralSprite;
        private Texture2D _ownedBackgroundTexture;
        private Sprite _ownedBackgroundSprite;
        private ThreatMeterArtworkData _artwork;
        private float _glowDelayRemaining;
        private TextMeshProUGUI _exactValue;
        private string _appliedColorText;
        private string _appliedFallbackColorText;
        private string _appliedRedColorText;
        private string _appliedFallbackRedColorText;
        private string _lastInvalidColorText;
        private string _lastInvalidRedColorText;
        private Color _appliedColor;
        private float _lastColorThreat = -1f;
        private float _lastBrightness = -1f;
        private float _lastMinimumVisualScale = -1f;
        private float _lastMaximumVisualScale = -1f;
        private float _lastMaximumRedBlend = -1f;
        private float _lastThreat = -1f;
        private int _lastExactThreatValue = int.MinValue;
        private bool _visible;
        private bool _buildFailureLogged;
        private bool _hasPositionSnapshot;
        private Transform _lastPositionParent;
        private Vector2 _lastHealthPosition;
        private Vector2 _lastManaPosition;
        private float _lastOffsetX;
        private float _lastOffsetY;
        private bool _lastPlaceBelowResourceBars;
        private RectTransform _summonParent;
        private Vector2 _summonBaselinePosition;
        private Vector2 _lastAppliedSummonPosition;
        private bool _hasSummonPositionSnapshot;

        public ThreatMeterController(ManualLogSource log)
        {
            _log = log;
        }

        public void Attach(VHeroHUD heroHud)
        {
            if (heroHud == null || (ReferenceEquals(heroHud, _heroHud)
                && _root != null && _bar != null))
            {
                return;
            }

            Release();
            try
            {
                System.Diagnostics.Stopwatch artworkTimer = System.Diagnostics.Stopwatch.StartNew();
                VCHeroBars nativeBars = heroHud.GetComponentInChildren<VCHeroBars>(true);
                Image nativeImage = nativeBars == null || _barsImageField == null
                    ? null : _barsImageField.GetValue(nativeBars) as Image;
                if (nativeImage == null || nativeImage.transform.parent == null)
                {
                    throw new InvalidOperationException("the native Hero resource bars were not available");
                }

                _heroHud = heroHud;
                _sourceBars = nativeImage.rectTransform;
                // Own only graphics: cloning the combined native controller would
                // retain its stat listeners, materials and time-dependent updates.
                _root = new GameObject("EyesInTheDarkWyrdThreatMeter",
                    typeof(RectTransform), typeof(LayoutElement));
                _root.hideFlags = HideFlags.DontSave;
                _root.layer = nativeImage.gameObject.layer;
                _root.SetActive(false);
                _root.transform.SetParent(_sourceBars.parent, false);
                _root.GetComponent<LayoutElement>().ignoreLayout = true;

                CreateNativeArtwork(nativeImage.material);
                Image background = CreateMeterImage("Threat Background", _ownedBackgroundSprite);
                background.color = Color.white;
                _glow = CreateMeterImage("Threat Glow", _ownedNeutralSprite);
                _glow.type = Image.Type.Filled;
                _glow.fillMethod = Image.FillMethod.Horizontal;
                _glow.fillAmount = 0f;
                _glow.color = new Color(1f, 1f, 1f, 0f);
                _bar = CreateMeterImage("Threat Fill", _ownedNeutralSprite);
                _bar.type = Image.Type.Filled;
                _bar.fillMethod = Image.FillMethod.Horizontal;
                _bar.fillAmount = 0f;
                _bars = new[] { _bar, _glow };
                _animation = CreateMeterImage("Threat Shimmer", _ownedNeutralSprite);
                _animation.type = Image.Type.Filled;
                _animation.fillMethod = Image.FillMethod.Horizontal;
                _animation.fillAmount = 0f;
                // VFX_UI squares vertex alpha. This leaves a subtle ~12%
                // overlay while the ordinary UI fill owns steady color.
                _animation.color = new Color(1f, 1f, 1f, 0.35f);
                bool hasAnimation = false;
                foreach (Graphic graphic in heroHud.GetComponentsInChildren<Graphic>(true))
                {
                    Material material = graphic.material;
                    if (material != null && material.shader != null
                        && material.shader.name == AnimatedBarShaderName
                        && material.HasProperty(AnimatedBarSpeedId))
                    {
                        _animation.material = material;
                        hasAnimation = true;
                        break;
                    }
                }
                ApplyColor(DefaultPurpleColorText, DefaultPurpleColorText,
                    DefaultPurpleRedColorText, DefaultPurpleRedColorText,
                    1.0f, 0f, 0.8f, 1.2f, 0.8f);
                if (!TryMirrorVisuals(_root, true, true))
                {
                    throw new InvalidOperationException("the native mana artwork could not be mirrored");
                }
                hasAnimation = hasAnimation && _ownedAnimationMaterials.Count > 0;
                _animation.enabled = hasAnimation;
                ApplyAnimationColor(_appliedColor);
                Position(0f, 0f, false);
                _visible = false;
                _buildFailureLogged = false;
                artworkTimer.Stop();
                _log.LogInfo("Created the native mana-shaped Wyrd Threat meter: artwork="
                    + _ownedNeutralTexture.width + "x" + _ownedNeutralTexture.height
                    + "; fill=" + _bar.material.shader.name
                    + "; shimmer=" + (hasAnimation ? _animation.material.shader.name : "unavailable")
                    + "; mirrored=X,Y; native bounds="
                    + _artwork.MinimumX.ToString("0.###", CultureInfo.InvariantCulture)
                    + ".." + _artwork.MaximumX.ToString("0.###", CultureInfo.InvariantCulture)
                    + "; extractionMs=" + artworkTimer.ElapsedMilliseconds + ".");
                if (_ownedAnimationMaterials.Count == 0)
                {
                    _log.LogWarning("The native mana-shaped threat meter is active with static artwork; the HUD's animated UI material was unavailable.");
                }
            }
            catch (Exception exception)
            {
                Release();
                if (!_buildFailureLogged)
                {
                    _buildFailureLogged = true;
                    _log.LogWarning("Could not create the Wyrd Threat meter; threat gameplay remains active: "
                        + exception.GetBaseException().Message);
                }
            }
        }

        private void CreateNativeArtwork(Material nativeMaterial)
        {
            if (nativeMaterial == null || nativeMaterial.shader == null
                || nativeMaterial.shader.name != NativeBarsShaderName
                || !nativeMaterial.HasProperty(NativeForegroundProperty)
                || !nativeMaterial.HasProperty(NativeBackgroundProperty)
                || !nativeMaterial.HasProperty("_MPBounds"))
            {
                throw new InvalidOperationException("the native Hero bars shader or texture bindings changed");
            }
            Texture foreground = nativeMaterial.GetTexture(NativeForegroundProperty);
            Texture background = nativeMaterial.GetTexture(NativeBackgroundProperty);
            Vector4 bounds = nativeMaterial.GetVector("_MPBounds");
            byte[] foregroundPixels = CopyNativeTexturePixels(foreground);
            byte[] backgroundPixels = CopyNativeTexturePixels(background);
            _artwork = ThreatMeterArtwork.Create(foregroundPixels, foreground.width, foreground.height,
                backgroundPixels, background.width, background.height, bounds.x, bounds.y);
            _ownedNeutralTexture = CreateOwnedTexture("EyesNativeManaArtwork", _artwork,
                _artwork.Foreground);
            _ownedBackgroundTexture = CreateOwnedTexture("EyesNativeManaBackground", _artwork,
                _artwork.Background);
            _ownedNeutralSprite = CreateOwnedSprite(_ownedNeutralTexture);
            _ownedBackgroundSprite = CreateOwnedSprite(_ownedBackgroundTexture);
            _artwork.Foreground = null;
            _artwork.Background = null;
            _log.LogDebug("Threat artwork sources: " + foreground.name + "; " + background.name + ".");
        }

        private static byte[] CopyNativeTexturePixels(Texture source)
        {
            if (source == null || source.width < 1 || source.height < 1
                || source.width > 2048 || source.height > 2048)
            {
                throw new InvalidOperationException("the native resource texture is missing or exceeds the supported dimensions");
            }
            RenderTexture previousTarget = RenderTexture.active;
            bool previousSrgbWrite = GL.sRGBWrite;
            RenderTexture temporary = null;
            Texture2D readable = null;
            try
            {
                temporary = RenderTexture.GetTemporary(source.width, source.height, 0,
                    RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
                Graphics.Blit(source, temporary);
                RenderTexture.active = temporary;
                readable = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
                readable.ReadPixels(new Rect(0f, 0f, source.width, source.height), 0, 0, false);
                Color32[] colors = readable.GetPixels32();
                byte[] result = new byte[colors.Length * 4];
                for (int index = 0; index < colors.Length; index++)
                {
                    int offset = index * 4;
                    result[offset] = colors[index].r;
                    result[offset + 1] = colors[index].g;
                    result[offset + 2] = colors[index].b;
                    result[offset + 3] = colors[index].a;
                }
                return result;
            }
            finally
            {
                RenderTexture.active = previousTarget;
                GL.sRGBWrite = previousSrgbWrite;
                if (temporary != null) RenderTexture.ReleaseTemporary(temporary);
                if (readable != null) UnityEngine.Object.Destroy(readable);
            }
        }

        private static Texture2D CreateOwnedTexture(string name, ThreatMeterArtworkData artwork, byte[] pixels)
        {
            Texture2D texture = new Texture2D(artwork.Width, artwork.Height, TextureFormat.RGBA32, false);
            try
            {
                texture.name = name;
                texture.hideFlags = HideFlags.DontSave;
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Bilinear;
                texture.LoadRawTextureData(pixels);
                texture.Apply(false, true);
                return texture;
            }
            catch
            {
                UnityEngine.Object.Destroy(texture);
                throw;
            }
        }

        private static Sprite CreateOwnedSprite(Texture2D texture)
        {
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        private Image CreateMeterImage(string name, Sprite sprite)
        {
            GameObject child = new GameObject(name, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
            child.hideFlags = HideFlags.DontSave;
            child.layer = _root.layer;
            RectTransform rect = (RectTransform)child.transform;
            rect.SetParent(_root.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image image = child.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        public void Detach(VHeroHUD heroHud)
        {
            if (heroHud == null || ReferenceEquals(heroHud, _heroHud))
            {
                Release();
            }
        }

        public void Update(
            float threat,
            bool visible,
            string colorText,
            string fallbackColorText,
            string redColorText,
            string fallbackRedColorText,
            float brightness,
            float minimumVisualScale,
            float maximumVisualScale,
            float maximumRedBlend,
            bool showExactValue,
            float offsetX,
            float offsetY,
            bool placeBelowResourceBars,
            bool adjustSummonUiForThreatMeter,
            float summonUiExtraOffsetY)
        {
            UpdateSummonUiPosition(
                visible,
                placeBelowResourceBars,
                adjustSummonUiForThreatMeter,
                summonUiExtraOffsetY);
            if (_root == null || _bar == null)
            {
                return;
            }

            ApplyColor(
                colorText,
                fallbackColorText,
                redColorText,
                fallbackRedColorText,
                brightness,
                threat,
                minimumVisualScale,
                maximumVisualScale,
                maximumRedBlend);
            if (NeedsPosition(
                offsetX,
                offsetY,
                placeBelowResourceBars))
            {
                Position(
                    offsetX,
                    offsetY,
                    placeBelowResourceBars);
                CapturePosition(
                    offsetX,
                    offsetY,
                    placeBelowResourceBars);
            }
            float clamped = Mathf.Clamp(threat, 0f, 100f);
            float percent = clamped / 100f;
            UpdateFill(percent, visible);

            EnsureExactValue(showExactValue);
            if (_exactValue != null)
            {
                bool exactVisible = visible && showExactValue;
                if (_exactValue.gameObject.activeSelf != exactVisible)
                {
                    _exactValue.gameObject.SetActive(exactVisible);
                }
                int rounded = Mathf.RoundToInt(clamped);
                if (visible
                    && showExactValue
                    && rounded != _lastExactThreatValue)
                {
                    _exactValue.text = rounded.ToString(
                        CultureInfo.InvariantCulture);
                    _lastExactThreatValue = rounded;
                }
            }

            _visible = visible;
            _lastThreat = clamped;
            if (_root.activeSelf != visible)
            {
                _root.SetActive(visible);
            }
        }

        private void UpdateFill(float percent, bool visible)
        {
            if (!visible || !_visible)
            {
                _bar.fillAmount = visible ? percent : 0f;
                _glow.fillAmount = _bar.fillAmount;
                _glowDelayRemaining = 0f;
            }
            else
            {
                float deltaTime = Mathf.Max(0f, Time.unscaledDeltaTime);
                if (_lastThreat >= 0f && percent < _lastThreat / 100f - 0.0001f
                    && _glowDelayRemaining <= 0f && _glow.fillAmount <= _bar.fillAmount + 0.001f)
                {
                    _glow.fillAmount = Mathf.Max(_glow.fillAmount, _bar.fillAmount);
                    _glowDelayRemaining = 0.5f;
                }
                _bar.fillAmount = Mathf.MoveTowards(_bar.fillAmount, percent, deltaTime * 2f);
                _glowDelayRemaining = Mathf.Max(0f, _glowDelayRemaining - deltaTime);
                if (_glowDelayRemaining <= 0f)
                {
                    _glow.fillAmount = Mathf.MoveTowards(_glow.fillAmount, percent, deltaTime);
                }
                _glow.fillAmount = Mathf.Max(_bar.fillAmount, _glow.fillAmount);
            }
            Color glowColor = _glow.color;
            glowColor.a = visible && _glow.fillAmount > _bar.fillAmount + 0.001f ? 0.45f : 0f;
            _glow.color = glowColor;
            _animation.fillAmount = _bar.fillAmount;
        }

        public void Release()
        {
            RestoreSummonUiPosition();
            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root);
            }
            for (int index = 0;
                index < _ownedAnimationMaterials.Count;
                index++)
            {
                Material material = _ownedAnimationMaterials[index];
                if (material != null)
                {
                    UnityEngine.Object.Destroy(material);
                }
            }
            _ownedAnimationMaterials.Clear();
            if (_ownedNeutralSprite != null) UnityEngine.Object.Destroy(_ownedNeutralSprite);
            if (_ownedNeutralTexture != null) UnityEngine.Object.Destroy(_ownedNeutralTexture);
            if (_ownedBackgroundSprite != null) UnityEngine.Object.Destroy(_ownedBackgroundSprite);
            if (_ownedBackgroundTexture != null) UnityEngine.Object.Destroy(_ownedBackgroundTexture);
            _ownedNeutralSprite = null;
            _ownedNeutralTexture = null;
            _ownedBackgroundSprite = null;
            _ownedBackgroundTexture = null;
            _artwork = null;
            _glowDelayRemaining = 0f;
            _heroHud = null;
            _sourceBars = null;
            _root = null;
            _bar = null;
            _glow = null;
            _animation = null;
            _bars = null;
            _exactValue = null;
            _appliedColorText = null;
            _appliedRedColorText = null;
            _appliedFallbackRedColorText = null;
            _lastInvalidColorText = null;
            _lastInvalidRedColorText = null;
            _lastColorThreat = -1f;
            _lastBrightness = -1f;
            _lastMinimumVisualScale = -1f;
            _lastMaximumVisualScale = -1f;
            _lastMaximumRedBlend = -1f;
            _lastThreat = -1f;
            _lastExactThreatValue = int.MinValue;
            _visible = false;
            _hasPositionSnapshot = false;
            _lastPositionParent = null;
        }

        private void UpdateSummonUiPosition(
            bool visible,
            bool placeBelowResourceBars,
            bool adjustSummonUiForThreatMeter,
            float summonUiExtraOffsetY)
        {
            bool shouldAdjust = visible
                && !placeBelowResourceBars
                && adjustSummonUiForThreatMeter;
            RectTransform summonParent = _heroHud == null
                ? null
                : _heroHud.HeroSummonsParent as RectTransform;
            if (!shouldAdjust || summonParent == null)
            {
                RestoreSummonUiPosition();
                return;
            }

            if (_hasSummonPositionSnapshot
                && !ReferenceEquals(summonParent, _summonParent))
            {
                RestoreSummonUiPosition();
            }

            if (!_hasSummonPositionSnapshot)
            {
                _summonParent = summonParent;
                _summonBaselinePosition = summonParent.anchoredPosition;
                _hasSummonPositionSnapshot = true;
            }
            else if (!Approximately(
                summonParent.anchoredPosition,
                _lastAppliedSummonPosition))
            {
                // Another HUD owner or layout pass has established a new
                // baseline. Preserve it, then layer our offset on top.
                _summonBaselinePosition = summonParent.anchoredPosition;
            }

            float rowHeight = ResourceBarRowHeightInSummonParentLocal(
                summonParent);
            Vector2 appliedPosition = _summonBaselinePosition
                + Vector2.up * (rowHeight
                    + Reference1440pOffsetInLocalUnits(
                        summonParent,
                        summonUiExtraOffsetY));
            if (!Approximately(
                summonParent.anchoredPosition,
                appliedPosition))
            {
                summonParent.anchoredPosition = appliedPosition;
            }

            _lastAppliedSummonPosition = appliedPosition;
        }

        private void RestoreSummonUiPosition()
        {
            if (!_hasSummonPositionSnapshot)
            {
                return;
            }

            if (_summonParent != null
                && Approximately(
                    _summonParent.anchoredPosition,
                    _lastAppliedSummonPosition))
            {
                _summonParent.anchoredPosition = _summonBaselinePosition;
            }

            _summonParent = null;
            _summonBaselinePosition = Vector2.zero;
            _lastAppliedSummonPosition = Vector2.zero;
            _hasSummonPositionSnapshot = false;
        }

        private float ResourceBarRowHeightInSummonParentLocal(RectTransform summonParent)
        {
            if (_sourceBars == null || _artwork == null || summonParent.parent == null)
            {
                return 0f;
            }
            Transform summonLayoutParent = summonParent.parent;
            Vector3 worldSpacing = _sourceBars.TransformVector(
                Vector3.up * Mathf.Abs(_sourceBars.rect.height)
                    * (ThreatMeterArtwork.ManaHeight + _artwork.TopGap));
            return Mathf.Abs(summonLayoutParent.InverseTransformVector(worldSpacing).y);
        }

        private static float Reference1440pOffsetInLocalUnits(
            RectTransform target,
            float referencePixels)
        {
            Canvas canvas = target == null
                ? null
                : target.GetComponentInParent<Canvas>();
            Canvas rootCanvas = canvas == null ? null : canvas.rootCanvas;
            float canvasScale = rootCanvas != null
                ? rootCanvas.scaleFactor
                : canvas != null ? canvas.scaleFactor : 1f;
            if (canvasScale <= 0.0001f)
            {
                canvasScale = 1f;
            }

            return SafeOffset(referencePixels)
                * Mathf.Max(Screen.height, 1)
                / ReferenceScreenHeight
                / canvasScale;
        }

        private bool NeedsPosition(float offsetX, float offsetY, bool placeBelowResourceBars)
        {
            if (_sourceBars == null || _root == null)
            {
                return false;
            }
            _sourceBars.GetWorldCorners(_resourceCorners);
            return !_hasPositionSnapshot
                || !Approximately(new Vector2(_resourceCorners[0].x, _resourceCorners[0].y), _lastHealthPosition)
                || !Approximately(new Vector2(_resourceCorners[2].x, _resourceCorners[2].y), _lastManaPosition)
                || !Approximately(offsetX, _lastOffsetX)
                || !Approximately(offsetY, _lastOffsetY)
                || placeBelowResourceBars != _lastPlaceBelowResourceBars
                || !ReferenceEquals(_root.transform.parent, _lastPositionParent);
        }

        private void CapturePosition(float offsetX, float offsetY, bool placeBelowResourceBars)
        {
            _sourceBars.GetWorldCorners(_resourceCorners);
            _lastHealthPosition = new Vector2(_resourceCorners[0].x, _resourceCorners[0].y);
            _lastManaPosition = new Vector2(_resourceCorners[2].x, _resourceCorners[2].y);
            _lastOffsetX = offsetX;
            _lastOffsetY = offsetY;
            _lastPlaceBelowResourceBars = placeBelowResourceBars;
            _lastPositionParent = _root.transform.parent;
            _hasPositionSnapshot = true;
        }

        private static bool Approximately(float left, float right)
        {
            return Mathf.Abs(left - right) <= 0.01f;
        }

        private static bool Approximately(Vector2 left, Vector2 right)
        {
            return (left - right).sqrMagnitude <= 0.0001f;
        }

        private void ApplyColor(
            string colorText,
            string fallbackColorText,
            string redColorText,
            string fallbackRedColorText,
            float brightness,
            float threat,
            float minimumVisualScale,
            float maximumVisualScale,
            float maximumRedBlend)
        {
            string configuredColor = colorText ?? string.Empty;
            string fallbackColor = fallbackColorText ?? DefaultPurpleColorText;
            string configuredRed = redColorText ?? string.Empty;
            string fallbackRed = fallbackRedColorText
                ?? DefaultPurpleRedColorText;
            if (string.Equals(
                configuredColor,
                _appliedColorText,
                StringComparison.Ordinal)
                && string.Equals(
                    fallbackColor,
                    _appliedFallbackColorText,
                    StringComparison.Ordinal)
                && string.Equals(
                    configuredRed,
                    _appliedRedColorText,
                    StringComparison.Ordinal)
                && string.Equals(
                    fallbackRed,
                    _appliedFallbackRedColorText,
                    StringComparison.Ordinal)
                && Math.Abs(threat - _lastColorThreat) <= 0.0001f
                && Math.Abs(brightness - _lastBrightness) <= 0.0001f
                && Math.Abs(minimumVisualScale - _lastMinimumVisualScale)
                    <= 0.0001f
                && Math.Abs(maximumVisualScale - _lastMaximumVisualScale)
                    <= 0.0001f
                && Math.Abs(maximumRedBlend - _lastMaximumRedBlend)
                    <= 0.0001f)
            {
                return;
            }

            Color color;
            if (!ColorUtility.TryParseHtmlString(
                configuredColor,
                out color))
            {
                ColorUtility.TryParseHtmlString(
                    fallbackColor,
                    out color);
                if (!string.Equals(
                    configuredColor,
                    _lastInvalidColorText,
                    StringComparison.Ordinal))
                {
                    _lastInvalidColorText = configuredColor;
                    _log.LogWarning(
                        "The active threat meter base color is invalid; using "
                        + fallbackColor
                        + ".");
                }
            }
            else
            {
                _lastInvalidColorText = null;
            }

            Color redColor;
            if (!ColorUtility.TryParseHtmlString(
                configuredRed,
                out redColor))
            {
                ColorUtility.TryParseHtmlString(
                    fallbackRed,
                    out redColor);
                if (!string.Equals(
                    configuredRed,
                    _lastInvalidRedColorText,
                    StringComparison.Ordinal))
                {
                    _lastInvalidRedColorText = configuredRed;
                    _log.LogWarning(
                        "The active threat meter target color is invalid; using "
                        + fallbackRed
                        + ".");
                }
            }
            else
            {
                _lastInvalidRedColorText = null;
            }

            color = WyrdVisualMath.ShiftTowardRed(
                color,
                redColor,
                threat,
                maximumRedBlend);
            color = WyrdVisualMath.ScaleRgb(
                color,
                Mathf.Max(0f, brightness)
                    * BrightnessScale
                    * WyrdVisualMath.ThreatScale(
                        threat,
                        minimumVisualScale,
                        maximumVisualScale));

            if (_bars != null)
            {
                for (int index = 0; index < _bars.Length; index++)
                {
                    Image bar = _bars[index];
                    if (bar == null)
                    {
                        continue;
                    }

                    Color existing = bar.color;
                    bar.color = new Color(
                        color.r,
                        color.g,
                        color.b,
                        existing.a);
                }
            }

            _appliedColor = new Color(
                color.r,
                color.g,
                color.b,
                0.96f);
            ApplyAnimationColor(_appliedColor);
            if (_exactValue != null)
            {
                _exactValue.color = _appliedColor;
            }

            _appliedColorText = configuredColor;
            _appliedFallbackColorText = fallbackColor;
            _appliedRedColorText = configuredRed;
            _appliedFallbackRedColorText = fallbackRed;
            _lastColorThreat = threat;
            _lastBrightness = brightness;
            _lastMinimumVisualScale = minimumVisualScale;
            _lastMaximumVisualScale = maximumVisualScale;
            _lastMaximumRedBlend = maximumRedBlend;
        }

        private void ApplyAnimationColor(Color color)
        {
            // Keep vertex RGB white: VFX_UI multiplies vertex tint twice.
            // Its private material receives hue in linear shader space instead.
            Color linear = color.linear;
            linear.a = 1f;
            for (int index = 0; index < _ownedAnimationMaterials.Count; index++)
            {
                _ownedAnimationMaterials[index].SetColor(AnimatedBarColorId, linear);
            }
        }

        private void Position(float offsetX, float offsetY, bool placeBelowResourceBars)
        {
            RectTransform threat = _root == null ? null : _root.transform as RectTransform;
            if (_sourceBars == null || _artwork == null || threat == null || threat.parent == null)
            {
                return;
            }
            _sourceBars.GetWorldCorners(_resourceCorners);
            Vector3 bottom = threat.parent.InverseTransformPoint(_resourceCorners[0]);
            Vector3 top = threat.parent.InverseTransformPoint(_resourceCorners[2]);
            float rowHeight = Mathf.Max(1f, Mathf.Abs(top.y - bottom.y)
                * ThreatMeterArtwork.ManaHeight * ThreatMeterArtwork.HeightScale);
            threat.anchorMin = threat.anchorMax = new Vector2(0.5f, 0.5f);
            threat.pivot = new Vector2(0.5f, 0.5f);
            threat.sizeDelta = new Vector2(Mathf.Abs(top.x - bottom.x)
                * (_artwork.MaximumX - _artwork.MinimumX), rowHeight);
            float centerY = ThreatMeterArtwork.CenterY(_artwork, placeBelowResourceBars);
            threat.localPosition = new Vector3(
                Mathf.LerpUnclamped(bottom.x, top.x, (_artwork.MinimumX + _artwork.MaximumX) * 0.5f
                    + ThreatMeterArtwork.HorizontalAlignment)
                    + SafeOffset(offsetX),
                Mathf.LerpUnclamped(bottom.y, top.y, centerY) + SafeOffset(offsetY), 0f);
        }

        private bool TryMirrorVisuals(
            GameObject root,
            bool mirrorHorizontally,
            bool mirrorVertically)
        {
            if (root == null
                || root.transform.childCount == 0
                || (!mirrorHorizontally && !mirrorVertically))
            {
                return false;
            }

            if (root.GetComponent<Graphic>() != null)
            {
                _log.LogWarning(
                    "Could not mirror the Wyrd Threat meter because its controller root renders UI artwork; the normal artwork remains active.");
                return false;
            }

            Transform[] originalChildren =
                new Transform[root.transform.childCount];
            for (int index = 0;
                index < originalChildren.Length;
                index++)
            {
                originalChildren[index] =
                    root.transform.GetChild(index);
            }

            List<Image> horizontalImages = new List<Image>();
            List<int> originalFillOrigins = new List<int>();
            Image[] images = mirrorHorizontally
                ? root.GetComponentsInChildren<Image>(true)
                : new Image[0];
            for (int index = 0; index < images.Length; index++)
            {
                Image image = images[index];
                if (image == null
                    || image.type != Image.Type.Filled
                    || image.fillMethod
                        != Image.FillMethod.Horizontal)
                {
                    continue;
                }

                if (image.fillOrigin != 0 && image.fillOrigin != 1)
                {
                    _log.LogWarning(
                        "Could not mirror the Wyrd Threat meter because a horizontal fill image has an unsupported origin; the normal artwork remains active.");
                    return false;
                }

                horizontalImages.Add(image);
                originalFillOrigins.Add(image.fillOrigin);
            }

            FieldInfo indicatorVerticalField = AccessTools.Field(
                typeof(FillBarWithIndicator),
                "vertical");
            FieldInfo indicatorInvertField = AccessTools.Field(
                typeof(FillBarWithIndicator),
                "invertIndicator");
            FillBarWithIndicator[] indicatorBars = mirrorHorizontally
                ? root.GetComponentsInChildren<
                    FillBarWithIndicator>(true)
                : new FillBarWithIndicator[0];
            List<FillBarWithIndicator> horizontalIndicatorBars =
                new List<FillBarWithIndicator>();
            List<bool> originalIndicatorInversions =
                new List<bool>();
            if (indicatorBars.Length > 0
                && (indicatorVerticalField == null
                    || indicatorInvertField == null))
            {
                _log.LogWarning(
                    "Could not mirror the Wyrd Threat meter because its fill-indicator layout is unavailable; the normal artwork remains active.");
                return false;
            }

            for (int index = 0;
                index < indicatorBars.Length;
                index++)
            {
                FillBarWithIndicator indicator =
                    indicatorBars[index];
                if (indicator == null
                    || (bool)indicatorVerticalField.GetValue(
                        indicator))
                {
                    continue;
                }

                horizontalIndicatorBars.Add(indicator);
                originalIndicatorInversions.Add(
                    (bool)indicatorInvertField.GetValue(
                        indicator));
            }

            FieldInfo anchorAxisField = AccessTools.Field(
                typeof(AnchorBar),
                "axis");
            FieldInfo anchorOriginXField = AccessTools.Field(
                typeof(AnchorBar),
                "originX");
            AnchorBar[] anchorBars = mirrorHorizontally
                ? root.GetComponentsInChildren<AnchorBar>(true)
                : new AnchorBar[0];
            List<AnchorBar> horizontalAnchorBars =
                new List<AnchorBar>();
            List<object> originalAnchorOrigins =
                new List<object>();
            if (anchorBars.Length > 0
                && (anchorAxisField == null
                    || anchorOriginXField == null))
            {
                _log.LogWarning(
                    "Could not mirror the Wyrd Threat meter because its anchor-fill layout is unavailable; the normal artwork remains active.");
                return false;
            }

            for (int index = 0; index < anchorBars.Length; index++)
            {
                AnchorBar anchorBar = anchorBars[index];
                if (anchorBar == null
                    || Convert.ToInt32(
                        anchorAxisField.GetValue(anchorBar),
                        CultureInfo.InvariantCulture) != 0)
                {
                    continue;
                }

                object origin = anchorOriginXField.GetValue(
                    anchorBar);
                int originValue = Convert.ToInt32(
                    origin,
                    CultureInfo.InvariantCulture);
                if (origin == null
                    || (originValue != 0 && originValue != 1))
                {
                    _log.LogWarning(
                        "Could not mirror the Wyrd Threat meter because a horizontal anchor has an unsupported origin; the normal artwork remains active.");
                    return false;
                }

                horizontalAnchorBars.Add(anchorBar);
                originalAnchorOrigins.Add(origin);
            }

            GameObject mirrorObject = null;
            try
            {
                mirrorObject = new GameObject(
                    "EyesInTheDarkWyrdThreatMeterMirror",
                    typeof(RectTransform));
                mirrorObject.layer = root.layer;
                RectTransform mirrorRect =
                    mirrorObject.GetComponent<RectTransform>();
                mirrorRect.SetParent(root.transform, false);
                mirrorRect.anchorMin = Vector2.zero;
                mirrorRect.anchorMax = Vector2.one;
                mirrorRect.offsetMin = Vector2.zero;
                mirrorRect.offsetMax = Vector2.zero;
                mirrorRect.pivot = new Vector2(0.5f, 0.5f);
                mirrorRect.localRotation = Quaternion.identity;
                mirrorRect.localScale = Vector3.one;

                for (int index = 0;
                    index < originalChildren.Length;
                    index++)
                {
                    originalChildren[index].SetParent(
                        mirrorRect,
                        true);
                }

                for (int index = 0;
                    index < horizontalImages.Count;
                    index++)
                {
                    horizontalImages[index].fillOrigin =
                        1 - originalFillOrigins[index];
                }

                for (int index = 0;
                    index < horizontalIndicatorBars.Count;
                    index++)
                {
                    indicatorInvertField.SetValue(
                        horizontalIndicatorBars[index],
                        !originalIndicatorInversions[index]);
                }

                for (int index = 0;
                    index < horizontalAnchorBars.Count;
                    index++)
                {
                    object origin = originalAnchorOrigins[index];
                    int mirroredOrigin = 1 - Convert.ToInt32(
                        origin,
                        CultureInfo.InvariantCulture);
                    anchorOriginXField.SetValue(
                        horizontalAnchorBars[index],
                        Enum.ToObject(
                            origin.GetType(),
                            mirroredOrigin));
                }

                mirrorRect.localScale = new Vector3(
                    mirrorHorizontally ? -1f : 1f,
                    mirrorVertically ? -1f : 1f,
                    1f);
                PreserveShaderAnimationDirection(
                    root,
                    mirrorHorizontally,
                    mirrorVertically);
                return true;
            }
            catch (Exception exception)
            {
                for (int index = 0;
                    index < horizontalImages.Count;
                    index++)
                {
                    if (horizontalImages[index] != null)
                    {
                        horizontalImages[index].fillOrigin =
                            originalFillOrigins[index];
                    }
                }

                for (int index = 0;
                    index < horizontalIndicatorBars.Count;
                    index++)
                {
                    if (horizontalIndicatorBars[index] != null)
                    {
                        indicatorInvertField.SetValue(
                            horizontalIndicatorBars[index],
                            originalIndicatorInversions[index]);
                    }
                }

                for (int index = 0;
                    index < horizontalAnchorBars.Count;
                    index++)
                {
                    if (horizontalAnchorBars[index] != null)
                    {
                        anchorOriginXField.SetValue(
                            horizontalAnchorBars[index],
                            originalAnchorOrigins[index]);
                    }
                }

                if (mirrorObject != null)
                {
                    RectTransform mirrorRect =
                        mirrorObject.transform as RectTransform;
                    if (mirrorRect != null)
                    {
                        mirrorRect.localScale = Vector3.one;
                    }

                    for (int index = 0;
                        index < originalChildren.Length;
                        index++)
                    {
                        Transform child = originalChildren[index];
                        if (child == null)
                        {
                            continue;
                        }

                        child.SetParent(root.transform, true);
                        child.SetSiblingIndex(index);
                    }

                    UnityEngine.Object.Destroy(mirrorObject);
                }

                _log.LogWarning(
                    "Could not mirror the Wyrd Threat meter; the normal artwork remains active: "
                    + exception.GetBaseException().Message);
                return false;
            }
        }

        private void PreserveShaderAnimationDirection(
            GameObject root,
            bool mirrorHorizontally,
            bool mirrorVertically)
        {
            Graphic[] graphics =
                root.GetComponentsInChildren<Graphic>(true);
            Dictionary<Material, Material> privateCopies = new Dictionary<Material, Material>();
            for (int index = 0; index < graphics.Length; index++)
            {
                Graphic graphic = graphics[index];
                Material sourceMaterial = graphic == null
                    ? null
                    : graphic.material;
                if (sourceMaterial == null
                    || sourceMaterial.shader == null
                    || !string.Equals(
                        sourceMaterial.shader.name,
                        AnimatedBarShaderName,
                        StringComparison.Ordinal)
                    || !sourceMaterial.HasProperty(AnimatedBarSpeedId))
                {
                    continue;
                }

                Material existingCopy;
                if (privateCopies.TryGetValue(sourceMaterial, out existingCopy))
                {
                    graphic.material = existingCopy;
                    continue;
                }

                Material ownedMaterial = null;
                try
                {
                    Vector4 speed = sourceMaterial.GetVector(
                        AnimatedBarSpeedId);
                    speed.x = mirrorHorizontally
                        ? -speed.x
                        : speed.x;
                    speed.y = mirrorVertically
                        ? -speed.y
                        : speed.y;

                    ownedMaterial = new Material(sourceMaterial);
                    ownedMaterial.name = sourceMaterial.name
                        + " (Eyes Threat Meter Animation)";
                    ownedMaterial.hideFlags = HideFlags.DontSave;
                    ownedMaterial.SetVector(
                        AnimatedBarSpeedId,
                        speed);
                    if (ownedMaterial.HasProperty(AnimatedBarColorId))
                    {
                        ownedMaterial.SetColor(
                            AnimatedBarColorId,
                            Color.white);
                    }
                    // The surviving material is authored for the radial Wyrd
                    // skill indicator. Remove those circular cutoffs and HDR
                    // orange settings before using it on a horizontal mana row.
                    ownedMaterial.SetFloat("_UsePolarCoordinates", 0f);
                    // The stable UI fill supplies the base. A zero floor keeps
                    // the shimmer from introducing a white color bias.
                    ownedMaterial.SetFloat("_Min", 0f);
                    ownedMaterial.SetFloat("_NoiseMultiply", 2f);
                    ownedMaterial.SetVector("_Tiling", new Vector4(6f, 1f, 0f, 0f));
                    ownedMaterial.SetVector("_RadialGradient1", new Vector4(-1f, 1f, 0f, 0f));
                    ownedMaterial.SetVector("_RadialGradient2", new Vector4(-1f, 1f, 0f, 0f));
                    graphic.material = ownedMaterial;
                    _ownedAnimationMaterials.Add(ownedMaterial);
                    privateCopies.Add(sourceMaterial, ownedMaterial);
                }
                catch (Exception exception)
                {
                    if (ownedMaterial != null)
                    {
                        UnityEngine.Object.Destroy(ownedMaterial);
                    }
                    // Preserve shaped artwork if the native animation cannot be
                    // configured. Do not retain an unsuitable shared material.
                    graphic.material = null;
                    _log.LogWarning(
                        "Could not preserve a mirrored Wyrd Threat meter shader animation direction: "
                        + exception.GetBaseException().Message);
                }
            }

        }

        private void EnsureExactValue(bool showExactValue)
        {
            if (!showExactValue
                || _exactValue != null
                || _root == null)
            {
                return;
            }

            GameObject label = new GameObject(
                "Exact Wyrd Threat",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            label.hideFlags = HideFlags.DontSave;
            RectTransform rect = (RectTransform)label.transform;
            rect.SetParent(_root.transform, false);
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(60f, 0f);
            rect.anchoredPosition = new Vector2(8f, 0f);

            _exactValue = label.GetComponent<TextMeshProUGUI>();
            _exactValue.raycastTarget = false;
            _exactValue.fontSize = 18f;
            _exactValue.alignment = TextAlignmentOptions.MidlineLeft;
            _exactValue.color = _appliedColor;

            TMP_Text sourceText = _heroHud == null
                ? null
                : _heroHud.GetComponentInChildren<TMP_Text>(true);
            if (sourceText != null)
            {
                _exactValue.font = sourceText.font;
                _exactValue.fontSharedMaterial =
                    sourceText.fontSharedMaterial;
            }
        }

        private static Component FindComponentByTypeName(
            GameObject root,
            string typeName)
        {
            Type type = AccessTools.TypeByName(typeName);
            return root == null || type == null
                ? null
                : root.GetComponentInChildren(type, true);
        }

        private static void DisableBehaviour(Component component)
        {
            Behaviour behaviour = component as Behaviour;
            if (behaviour != null)
            {
                behaviour.enabled = false;
            }
        }

        private static float SafeOffset(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value)
                ? 0f
                : value;
        }
    }
}
