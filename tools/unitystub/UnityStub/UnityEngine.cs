// UnityEngine 대역. Presentation이 쓰는 멤버만 손으로 적은 빈 껍데기다(tools/unitystub/check.sh).
// 여기에 멤버를 더할 때는 진짜 Unity API에 그 이름·인자 그대로 있는지 확인한다. 없는 것을 적으면 점검이 거짓 통과한다.
// 본문은 형식만 맞춘다. 실행하지 않는다.
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine
{
    // ---- 값 형식 ----
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => default;
        public static Vector2 one => new Vector2(1f, 1f);
        public static Vector2 up => new Vector2(0f, 1f);
        public static Vector2 right => new Vector2(1f, 0f);
        public float magnitude => 0f;
        public float sqrMagnitude => 0f;
        public Vector2 normalized => this;
        public void Normalize() { }
        public static float Distance(Vector2 a, Vector2 b) => 0f;
        public static float Dot(Vector2 a, Vector2 b) => 0f;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a;
        public static Vector2 operator +(Vector2 a, Vector2 b) => a;
        public static Vector2 operator -(Vector2 a, Vector2 b) => a;
        public static Vector2 operator -(Vector2 a) => a;
        public static Vector2 operator *(Vector2 a, float d) => a;
        public static Vector2 operator *(float d, Vector2 a) => a;
        public static Vector2 operator /(Vector2 a, float d) => a;
        public static bool operator ==(Vector2 a, Vector2 b) => true;
        public static bool operator !=(Vector2 a, Vector2 b) => false;
        public override bool Equals(object other) => true;
        public override int GetHashCode() => 0;
        public static implicit operator Vector2(Vector3 v) => default;
        public static implicit operator Vector3(Vector2 v) => default;
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y) { this.x = x; this.y = y; z = 0f; }
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => default;
        public static Vector3 one => new Vector3(1f, 1f, 1f);
        public static Vector3 up => new Vector3(0f, 1f, 0f);
        public static Vector3 right => new Vector3(1f, 0f, 0f);
        public static Vector3 forward => new Vector3(0f, 0f, 1f);
        public static Vector3 back => new Vector3(0f, 0f, -1f);
        public float magnitude => 0f;
        public float sqrMagnitude => 0f;
        public Vector3 normalized => this;
        public static float Distance(Vector3 a, Vector3 b) => 0f;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a;
        public static Vector3 operator +(Vector3 a, Vector3 b) => a;
        public static Vector3 operator -(Vector3 a, Vector3 b) => a;
        public static Vector3 operator -(Vector3 a) => a;
        public static Vector3 operator *(Vector3 a, float d) => a;
        public static Vector3 operator *(float d, Vector3 a) => a;
        public static Vector3 operator /(Vector3 a, float d) => a;
        public static bool operator ==(Vector3 a, Vector3 b) => true;
        public static bool operator !=(Vector3 a, Vector3 b) => false;
        public override bool Equals(object other) => true;
        public override int GetHashCode() => 0;
    }

    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public static Quaternion identity => default;
        public static Quaternion Euler(float x, float y, float z) => default;
        public static Quaternion Euler(Vector3 euler) => default;
        public static Quaternion AngleAxis(float angle, Vector3 axis) => default;
        public static Quaternion operator *(Quaternion a, Quaternion b) => a;
        public static Vector3 operator *(Quaternion rotation, Vector3 point) => point;
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1f; }
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => default;
        public static Color black => default;
        public static Color clear => default;
        public static Color red => default;
        public static Color green => default;
        public static Color blue => default;
        public static Color yellow => default;
        public static Color cyan => default;
        public static Color magenta => default;
        public static Color gray => default;
        public static Color grey => default;
        public float grayscale => 0f;
        public float maxColorComponent => 0f;
        public static Color Lerp(Color a, Color b, float t) => a;
        public static Color LerpUnclamped(Color a, Color b, float t) => a;
        public static Color HSVToRGB(float H, float S, float V) => default;
        public static void RGBToHSV(Color rgbColor, out float H, out float S, out float V) { H = 0f; S = 0f; V = 0f; }
        public static Color operator +(Color a, Color b) => a;
        public static Color operator -(Color a, Color b) => a;
        public static Color operator *(Color a, Color b) => a;
        public static Color operator *(Color a, float b) => a;
        public static Color operator *(float b, Color a) => a;
        public static Color operator /(Color a, float b) => a;
        public static bool operator ==(Color a, Color b) => true;
        public static bool operator !=(Color a, Color b) => false;
        public override bool Equals(object other) => true;
        public override int GetHashCode() => 0;
        public static implicit operator Vector4(Color c) => default;
        public static implicit operator Color(Vector4 v) => default;
    }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color32 Lerp(Color32 a, Color32 b, float t) => a;
        public static implicit operator Color32(Color c) => default;
        public static implicit operator Color(Color32 c) => default;
    }

    public struct Rect
    {
        public Rect(float x, float y, float width, float height) { this = default; }
        public Rect(Vector2 position, Vector2 size) { this = default; }
        public Rect(Rect source) { this = default; }
        public float x { get; set; }
        public float y { get; set; }
        public float width { get; set; }
        public float height { get; set; }
        public float xMin { get; set; }
        public float yMin { get; set; }
        public float xMax { get; set; }
        public float yMax { get; set; }
        public Vector2 position { get; set; }
        public Vector2 size { get; set; }
        public Vector2 center { get; set; }
        public Vector2 min { get; set; }
        public Vector2 max { get; set; }
        public static Rect zero => default;
        public bool Contains(Vector2 point) => false;
        public bool Contains(Vector3 point) => false;
        public bool Overlaps(Rect other) => false;
        public static bool operator ==(Rect a, Rect b) => true;
        public static bool operator !=(Rect a, Rect b) => false;
        public override bool Equals(object other) => true;
        public override int GetHashCode() => 0;
    }

    public struct Bounds
    {
        public Vector3 center { get; set; }
        public Vector3 size { get; set; }
        public Vector3 extents { get; set; }
        public Vector3 min { get; set; }
        public Vector3 max { get; set; }
    }

    public class RectOffset
    {
        public RectOffset() { }
        public RectOffset(int left, int right, int top, int bottom) { }
        public int left { get; set; }
        public int right { get; set; }
        public int top { get; set; }
        public int bottom { get; set; }
        public int horizontal => 0;
        public int vertical => 0;
    }

    public static class Mathf
    {
        public const float PI = 3.14159274f;
        public const float Deg2Rad = 0.0174532924f;
        public const float Rad2Deg = 57.29578f;
        public const float Infinity = float.PositiveInfinity;
        public const float NegativeInfinity = float.NegativeInfinity;
        public static readonly float Epsilon = float.Epsilon;
        public static float Sin(float f) => 0f;
        public static float Cos(float f) => 0f;
        public static float Tan(float f) => 0f;
        public static float Atan2(float y, float x) => 0f;
        public static float Sqrt(float f) => 0f;
        public static float Abs(float f) => 0f;
        public static int Abs(int value) => 0;
        public static float Min(float a, float b) => 0f;
        public static float Min(params float[] values) => 0f;
        public static int Min(int a, int b) => 0;
        public static float Max(float a, float b) => 0f;
        public static float Max(params float[] values) => 0f;
        public static int Max(int a, int b) => 0;
        public static float Pow(float f, float p) => 0f;
        public static float Exp(float power) => 0f;
        public static float Log(float f) => 0f;
        public static float Log(float f, float p) => 0f;
        public static float Log10(float f) => 0f;
        public static float Ceil(float f) => 0f;
        public static float Floor(float f) => 0f;
        public static float Round(float f) => 0f;
        public static int CeilToInt(float f) => 0;
        public static int FloorToInt(float f) => 0;
        public static int RoundToInt(float f) => 0;
        public static float Sign(float f) => 0f;
        public static float Clamp(float value, float min, float max) => 0f;
        public static int Clamp(int value, int min, int max) => 0;
        public static float Clamp01(float value) => 0f;
        public static float Lerp(float a, float b, float t) => 0f;
        public static float LerpUnclamped(float a, float b, float t) => 0f;
        public static float LerpAngle(float a, float b, float t) => 0f;
        public static float InverseLerp(float a, float b, float value) => 0f;
        public static float MoveTowards(float current, float target, float maxDelta) => 0f;
        public static float SmoothStep(float from, float to, float t) => 0f;
        public static float Repeat(float t, float length) => 0f;
        public static float PingPong(float t, float length) => 0f;
        public static float DeltaAngle(float current, float target) => 0f;
        public static bool Approximately(float a, float b) => false;
        public static float PerlinNoise(float x, float y) => 0f;
        public static int NextPowerOfTwo(int value) => 0;
    }

    public static class Random
    {
        public static float value => 0f;
        public static Vector2 insideUnitCircle => default;
        public static Vector3 insideUnitSphere => default;
        public static float Range(float minInclusive, float maxInclusive) => 0f;
        public static int Range(int minInclusive, int maxExclusive) => 0;
        public static void InitState(int seed) { }
    }

    // ---- 열거형 ----
    public enum FilterMode { Point = 0, Bilinear = 1, Trilinear = 2 }
    public enum TextureWrapMode { Repeat = 0, Clamp = 1, Mirror = 2, MirrorOnce = 3 }
    public enum TextureFormat { Alpha8 = 1, RGB24 = 3, RGBA32 = 4, ARGB32 = 5 }
    public enum SpriteMeshType { FullRect = 0, Tight = 1 }
    public enum SpriteDrawMode { Simple = 0, Sliced = 1, Tiled = 2 }
    public enum SpriteTileMode { Continuous = 0, Adaptive = 1 }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum FontStyle { Normal = 0, Bold = 1, Italic = 2, BoldAndItalic = 3 }
    public enum TextClipping { Overflow = 0, Clip = 1 }
    public enum ImagePosition { ImageLeft = 0, ImageAbove = 1, ImageOnly = 2, TextOnly = 3 }
    public enum ScaleMode { StretchToFill = 0, ScaleAndCrop = 1, ScaleToFit = 2 }
    public enum HideFlags { None = 0, HideInHierarchy = 1, HideInInspector = 2, DontSaveInEditor = 4, NotEditable = 8, DontSaveInBuild = 16, DontUnloadUnusedAsset = 32, DontSave = 52, HideAndDontSave = 61 }
    public enum CameraClearFlags { Skybox = 1, Color = 2, SolidColor = 2, Depth = 3, Nothing = 4 }
    public enum Space { World = 0, Self = 1 }
    public enum AudioRolloffMode { Logarithmic = 0, Linear = 1, Custom = 2 }
    public enum AudioSpeakerMode { Raw = 0, Mono = 1, Stereo = 2, Quad = 3, Surround = 4, Mode5point1 = 5, Mode7point1 = 6, Prologic = 7 }
    public enum LogType { Error = 0, Assert = 1, Warning = 2, Log = 3, Exception = 4 }
    public enum RuntimeInitializeLoadType { AfterSceneLoad = 0, BeforeSceneLoad = 1, AfterAssembliesLoaded = 2, BeforeSplashScreen = 3, SubsystemRegistration = 4 }
    public enum EventType
    {
        MouseDown = 0, MouseUp = 1, MouseMove = 2, MouseDrag = 3, KeyDown = 4, KeyUp = 5, ScrollWheel = 6, Repaint = 7, Layout = 8,
        DragUpdated = 9, DragPerform = 10, Ignore = 11, Used = 12, ValidateCommand = 13, ExecuteCommand = 14, DragExited = 15, ContextClick = 16,
        MouseEnterWindow = 20, MouseLeaveWindow = 21
    }
    public enum KeyCode
    {
        None = 0, Backspace = 8, Tab = 9, Return = 13, Escape = 27, Space = 32,
        Alpha0 = 48, Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9,
        A = 97, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
        Delete = 127,
        Keypad0 = 256, Keypad1, Keypad2, Keypad3, Keypad4, Keypad5, Keypad6, Keypad7, Keypad8, Keypad9,
        KeypadEnter = 271,
        UpArrow = 273, DownArrow = 274, RightArrow = 275, LeftArrow = 276,
        F1 = 282, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12,
        RightShift = 303, LeftShift = 304, RightControl = 305, LeftControl = 306, RightAlt = 307, LeftAlt = 308,
        Mouse0 = 323, Mouse1 = 324, Mouse2 = 325
    }

    // ---- 특성 ----
    [AttributeUsage(AttributeTargets.Field)] public sealed class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.Field)] public sealed class HideInInspector : Attribute { }
    [AttributeUsage(AttributeTargets.Field)] public class TooltipAttribute : Attribute { public TooltipAttribute(string tooltip) { } }
    [AttributeUsage(AttributeTargets.Field)] public class HeaderAttribute : Attribute { public HeaderAttribute(string header) { } }
    [AttributeUsage(AttributeTargets.Field)] public class SpaceAttribute : Attribute { public SpaceAttribute() { } public SpaceAttribute(float height) { } }
    [AttributeUsage(AttributeTargets.Field)] public sealed class RangeAttribute : Attribute { public RangeAttribute(float min, float max) { } }
    [AttributeUsage(AttributeTargets.Field)] public sealed class MinAttribute : Attribute { public MinAttribute(float min) { } }
    [AttributeUsage(AttributeTargets.Class)] public sealed class DisallowMultipleComponent : Attribute { }
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)] public sealed class RequireComponent : Attribute { public RequireComponent(Type requiredComponent) { } }
    [AttributeUsage(AttributeTargets.Class)] public sealed class AddComponentMenu : Attribute { public AddComponentMenu(string menuName) { } }
    [AttributeUsage(AttributeTargets.Class)] public sealed class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int order) { } }
    [AttributeUsage(AttributeTargets.Class)] public sealed class ExecuteAlways : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public sealed class ContextMenu : Attribute { public ContextMenu(string itemName) { } }
    [AttributeUsage(AttributeTargets.Method)]
    public class RuntimeInitializeOnLoadMethodAttribute : Attribute
    {
        public RuntimeInitializeOnLoadMethodAttribute() { }
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType loadType) { }
    }

    // ---- 개체 ----
    public class Object
    {
        public string name { get; set; }
        public HideFlags hideFlags { get; set; }
        public int GetInstanceID() => 0;
        public static void Destroy(Object obj) { }
        public static void Destroy(Object obj, float t) { }
        public static void DestroyImmediate(Object obj) { }
        public static void DontDestroyOnLoad(Object target) { }
        public static T Instantiate<T>(T original) where T : Object => original;
        public static T Instantiate<T>(T original, Transform parent) where T : Object => original;
        public static T FindObjectOfType<T>() where T : Object => null;
        public static T FindFirstObjectByType<T>() where T : Object => null;
        public static T FindAnyObjectByType<T>() where T : Object => null;
        public static T[] FindObjectsByType<T>(FindObjectsSortMode sortMode) where T : Object => null;
        public static implicit operator bool(Object exists) => false;
        public static bool operator ==(Object x, Object y) => true;
        public static bool operator !=(Object x, Object y) => false;
        public override bool Equals(object other) => true;
        public override int GetHashCode() => 0;
    }

    public enum FindObjectsSortMode { None = 0, InstanceID = 1 }

    public sealed class GameObject : Object
    {
        public GameObject() { }
        public GameObject(string name) { }
        public GameObject(string name, params Type[] components) { }
        public Transform transform => null;
        public bool activeSelf => false;
        public bool activeInHierarchy => false;
        public int layer { get; set; }
        public string tag { get; set; }
        public void SetActive(bool value) { }
        public T AddComponent<T>() where T : Component => null;
        public T GetComponent<T>() => default;
        public bool TryGetComponent<T>(out T component) { component = default; return false; }
        public T GetComponentInChildren<T>() => default;
        public T[] GetComponentsInChildren<T>() => null;
        public T[] GetComponentsInChildren<T>(bool includeInactive) => null;
        public static GameObject Find(string name) => null;
    }

    public class Component : Object
    {
        public Transform transform => null;
        public GameObject gameObject => null;
        public string tag { get; set; }
        public T GetComponent<T>() => default;
        public bool TryGetComponent<T>(out T component) { component = default; return false; }
        public T GetComponentInChildren<T>() => default;
        public T[] GetComponentsInChildren<T>() => null;
        public T[] GetComponentsInChildren<T>(bool includeInactive) => null;
        public T GetComponentInParent<T>() => default;
    }

    public class Transform : Component, IEnumerable
    {
        public Vector3 position { get; set; }
        public Vector3 localPosition { get; set; }
        public Vector3 localScale { get; set; }
        public Vector3 lossyScale => default;
        public Quaternion rotation { get; set; }
        public Quaternion localRotation { get; set; }
        public Vector3 eulerAngles { get; set; }
        public Vector3 localEulerAngles { get; set; }
        public Vector3 up { get; set; }
        public Vector3 right { get; set; }
        public Transform parent { get; set; }
        public int childCount => 0;
        public void SetParent(Transform p) { }
        public void SetParent(Transform parent, bool worldPositionStays) { }
        public Transform GetChild(int index) => null;
        public Transform Find(string n) => null;
        public void SetPositionAndRotation(Vector3 position, Quaternion rotation) { }
        public void SetLocalPositionAndRotation(Vector3 localPosition, Quaternion localRotation) { }
        public void Rotate(float xAngle, float yAngle, float zAngle) { }
        public void Translate(Vector3 translation) { }
        public void SetAsLastSibling() { }
        public void SetAsFirstSibling() { }
        public IEnumerator GetEnumerator() => null;
    }

    public class Behaviour : Component
    {
        public bool enabled { get; set; }
        public bool isActiveAndEnabled => false;
    }

    public class MonoBehaviour : Behaviour
    {
        public Coroutine StartCoroutine(IEnumerator routine) => null;
        public void StopCoroutine(Coroutine routine) { }
        public void StopAllCoroutines() { }
        public void Invoke(string methodName, float time) { }
        public void CancelInvoke() { }
        public static void print(object message) { }
    }

    public sealed class Coroutine { }
    public class YieldInstruction { }
    public sealed class WaitForSeconds : YieldInstruction { public WaitForSeconds(float seconds) { } }
    public sealed class WaitForEndOfFrame : YieldInstruction { }

    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject => null;
    }

    // ---- 그림 ----
    public class Texture : Object
    {
        public int width { get; set; }
        public int height { get; set; }
        public FilterMode filterMode { get; set; }
        public TextureWrapMode wrapMode { get; set; }
        public int anisoLevel { get; set; }
        public Vector2 texelSize => default;
    }

    public sealed class Texture2D : Texture
    {
        public Texture2D(int width, int height) { }
        public Texture2D(int width, int height, TextureFormat textureFormat, bool mipChain) { }
        public Texture2D(int width, int height, TextureFormat textureFormat, bool mipChain, bool linear) { }
        public static Texture2D whiteTexture => null;
        public static Texture2D blackTexture => null;
        public TextureFormat format => default;
        public bool isReadable => false;
        public void SetPixel(int x, int y, Color color) { }
        public Color GetPixel(int x, int y) => default;
        public void SetPixels(Color[] colors) { }
        public Color[] GetPixels() => null;
        public void SetPixels32(Color32[] colors) { }
        public Color32[] GetPixels32() => null;
        public void Apply() { }
        public void Apply(bool updateMipmaps) { }
        public void Apply(bool updateMipmaps, bool makeNoLongerReadable) { }
    }

    public sealed class Sprite : Object
    {
        public Texture2D texture => null;
        public Rect rect => default;
        public Rect textureRect => default;
        public Bounds bounds => default;
        public Vector2 pivot => default;
        public float pixelsPerUnit => 0f;
        public Vector4 border => default;
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot) => null;
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit) => null;
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit, uint extrude) => null;
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit, uint extrude, SpriteMeshType meshType) => null;
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit, uint extrude, SpriteMeshType meshType, Vector4 border) => null;
    }

    public class Renderer : Component
    {
        public bool enabled { get; set; }
        public Material material { get; set; }
        public Material sharedMaterial { get; set; }
        public int sortingOrder { get; set; }
        public string sortingLayerName { get; set; }
        public int sortingLayerID { get; set; }
        public Bounds bounds => default;
        public bool isVisible => false;
    }

    public sealed class SpriteRenderer : Renderer
    {
        public Sprite sprite { get; set; }
        public Color color { get; set; }
        public bool flipX { get; set; }
        public bool flipY { get; set; }
        public SpriteDrawMode drawMode { get; set; }
        public SpriteTileMode tileMode { get; set; }
        public Vector2 size { get; set; }
    }

    public sealed class Shader : Object
    {
        public static Shader Find(string name) => null;
        public static int PropertyToID(string name) => 0;
    }

    public class Material : Object
    {
        public Material(Shader shader) { }
        public Material(Material source) { }
        public Shader shader { get; set; }
        public Color color { get; set; }
        public Texture mainTexture { get; set; }
        public int renderQueue { get; set; }
        public bool HasProperty(string name) => false;
        public void SetColor(string name, Color value) { }
        public void SetFloat(string name, float value) { }
        public void SetInt(string name, int value) { }
        public void SetTexture(string name, Texture value) { }
        public void EnableKeyword(string keyword) { }
        public void DisableKeyword(string keyword) { }
    }

    public sealed class Camera : Behaviour
    {
        public static Camera main => null;
        public bool orthographic { get; set; }
        public float orthographicSize { get; set; }
        public float aspect { get; set; }
        public Color backgroundColor { get; set; }
        public CameraClearFlags clearFlags { get; set; }
        public float nearClipPlane { get; set; }
        public float farClipPlane { get; set; }
        public float depth { get; set; }
        public int pixelWidth => 0;
        public int pixelHeight => 0;
        public Rect pixelRect { get; set; }
        public Vector3 WorldToScreenPoint(Vector3 position) => default;
        public Vector3 ScreenToWorldPoint(Vector3 position) => default;
        public Vector3 WorldToViewportPoint(Vector3 position) => default;
        public Vector3 ViewportToWorldPoint(Vector3 position) => default;
    }

    public sealed class Font : Object
    {
        public Font() { }
        public Font(string name) { }
        public int fontSize => 0;
        public int lineHeight => 0;
        public bool dynamic => false;
        public Material material { get; set; }
        public static Font CreateDynamicFontFromOSFont(string fontname, int size) => null;
        public static Font CreateDynamicFontFromOSFont(string[] fontnames, int size) => null;
        public static string[] GetOSInstalledFontNames() => null;
        public static event Action<Font> textureRebuilt;
    }

    public static class Screen
    {
        public static int width => 0;
        public static int height => 0;
        public static float dpi => 0f;
        public static bool fullScreen { get; set; }
        public static Rect safeArea => default;
    }

    public static class Time
    {
        public static float time => 0f;
        public static float deltaTime => 0f;
        public static float unscaledTime => 0f;
        public static float unscaledDeltaTime => 0f;
        public static float fixedDeltaTime { get; set; }
        public static float timeScale { get; set; }
        public static float realtimeSinceStartup => 0f;
        public static int frameCount => 0;
    }

    public static class Application
    {
        public static bool isPlaying => false;
        public static bool isEditor => false;
        public static bool isFocused => false;
        public static int targetFrameRate { get; set; }
        public static string dataPath => null;
        public static string persistentDataPath => null;
        public static string version => null;
        public static string unityVersion => null;
        public static bool runInBackground { get; set; }
        public static void Quit() { }
    }

    public static class QualitySettings
    {
        public static int vSyncCount { get; set; }
    }

    public static class Debug
    {
        public static void Log(object message) { }
        public static void Log(object message, Object context) { }
        public static void LogWarning(object message) { }
        public static void LogWarning(object message, Object context) { }
        public static void LogError(object message) { }
        public static void LogError(object message, Object context) { }
        public static void LogException(Exception exception) { }
        public static void Assert(bool condition) { }
        public static void Assert(bool condition, string message) { }
        public static void DrawLine(Vector3 start, Vector3 end, Color color) { }
    }

    public static class Resources
    {
        public static T Load<T>(string path) where T : Object => null;
        public static T[] LoadAll<T>(string path) where T : Object => null;
        public static T GetBuiltinResource<T>(string path) where T : Object => null;
        public static T[] FindObjectsOfTypeAll<T>() where T : Object => null;
    }

    // ---- 입력(옛 방식) ----
    public static class Input
    {
        public static Vector3 mousePosition => default;
        public static bool anyKeyDown => false;
        public static float GetAxisRaw(string axisName) => 0f;
        public static float GetAxis(string axisName) => 0f;
        public static bool GetKey(KeyCode key) => false;
        public static bool GetKeyDown(KeyCode key) => false;
        public static bool GetKeyUp(KeyCode key) => false;
        public static bool GetMouseButton(int button) => false;
        public static bool GetMouseButtonDown(int button) => false;
    }

    // ---- 소리 ----
    public sealed class AudioClip : Object
    {
        public float length => 0f;
        public int samples => 0;
        public int channels => 0;
        public int frequency => 0;
        public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream) => null;
        public bool SetData(float[] data, int offsetSamples) => false;
        public bool GetData(float[] data, int offsetSamples) => false;
    }

    public class AudioBehaviour : Behaviour { }

    public sealed class AudioSource : AudioBehaviour
    {
        public AudioClip clip { get; set; }
        public float volume { get; set; }
        public float pitch { get; set; }
        public float time { get; set; }
        public bool loop { get; set; }
        public bool mute { get; set; }
        public bool playOnAwake { get; set; }
        public bool isPlaying => false;
        public float spatialBlend { get; set; }
        public float panStereo { get; set; }
        public int priority { get; set; }
        public bool bypassEffects { get; set; }
        public bool bypassListenerEffects { get; set; }
        public bool bypassReverbZones { get; set; }
        public bool ignoreListenerPause { get; set; }
        public bool ignoreListenerVolume { get; set; }
        public AudioRolloffMode rolloffMode { get; set; }
        public float dopplerLevel { get; set; }
        public float reverbZoneMix { get; set; }
        public void Play() { }
        public void Stop() { }
        public void Pause() { }
        public void UnPause() { }
        public void PlayOneShot(AudioClip clip) { }
        public void PlayOneShot(AudioClip clip, float volumeScale) { }
    }

    public sealed class AudioListener : AudioBehaviour
    {
        public static float volume { get; set; }
        public static bool pause { get; set; }
    }

    public struct AudioConfiguration
    {
        public AudioSpeakerMode speakerMode;
        public int dspBufferSize;
        public int sampleRate;
        public int numRealVoices;
        public int numVirtualVoices;
    }

    public static class AudioSettings
    {
        public static int outputSampleRate { get; set; }
        public static double dspTime => 0d;
        public static AudioSpeakerMode speakerMode { get; set; }
        public static AudioSpeakerMode driverCapabilities => default;
        public static AudioConfiguration GetConfiguration() => default;
        public static bool Reset(AudioConfiguration config) => false;
        public static void GetDSPBufferSize(out int bufferLength, out int numBuffers) { bufferLength = 0; numBuffers = 0; }
    }

    // ---- IMGUI ----
    public sealed class Event
    {
        public static Event current => null;
        public EventType type { get; set; }
        public EventType rawType => default;
        public KeyCode keyCode { get; set; }
        public char character { get; set; }
        public Vector2 mousePosition { get; set; }
        public Vector2 delta { get; set; }
        public int button { get; set; }
        public int clickCount { get; set; }
        public bool shift { get; set; }
        public bool control { get; set; }
        public bool alt { get; set; }
        public bool command { get; set; }
        public bool isKey => false;
        public bool isMouse => false;
        public void Use() { }
        public EventType GetTypeForControl(int controlID) => default;
    }

    public class GUIContent
    {
        public static GUIContent none => null;
        public GUIContent() { }
        public GUIContent(string text) { }
        public GUIContent(Texture image) { }
        public GUIContent(string text, Texture image) { }
        public GUIContent(string text, string tooltip) { }
        public string text { get; set; }
        public Texture image { get; set; }
        public string tooltip { get; set; }
    }

    public sealed class GUIStyleState
    {
        public Texture2D background { get; set; }
        public Color textColor { get; set; }
    }

    public sealed class GUIStyle
    {
        public static GUIStyle none => null;
        public GUIStyle() { }
        public GUIStyle(GUIStyle other) { }
        public string name { get; set; }
        public GUIStyleState normal { get; set; }
        public GUIStyleState hover { get; set; }
        public GUIStyleState active { get; set; }
        public GUIStyleState focused { get; set; }
        public GUIStyleState onNormal { get; set; }
        public GUIStyleState onHover { get; set; }
        public GUIStyleState onActive { get; set; }
        public GUIStyleState onFocused { get; set; }
        public RectOffset border { get; set; }
        public RectOffset margin { get; set; }
        public RectOffset padding { get; set; }
        public RectOffset overflow { get; set; }
        public Font font { get; set; }
        public int fontSize { get; set; }
        public FontStyle fontStyle { get; set; }
        public TextAnchor alignment { get; set; }
        public bool wordWrap { get; set; }
        public bool richText { get; set; }
        public TextClipping clipping { get; set; }
        public ImagePosition imagePosition { get; set; }
        public Vector2 contentOffset { get; set; }
        public float fixedWidth { get; set; }
        public float fixedHeight { get; set; }
        public bool stretchWidth { get; set; }
        public bool stretchHeight { get; set; }
        public float lineHeight => 0f;
        public Vector2 CalcSize(GUIContent content) => default;
        public float CalcHeight(GUIContent content, float width) => 0f;
        public void CalcMinMaxWidth(GUIContent content, out float minWidth, out float maxWidth) { minWidth = 0f; maxWidth = 0f; }
        public void Draw(Rect position, bool isHover, bool isActive, bool on, bool hasKeyboardFocus) { }
        public void Draw(Rect position, string text, bool isHover, bool isActive, bool on, bool hasKeyboardFocus) { }
        public void Draw(Rect position, GUIContent content, bool isHover, bool isActive, bool on, bool hasKeyboardFocus) { }
        public static implicit operator GUIStyle(string str) => null;
    }

    public sealed class GUISkin : ScriptableObject
    {
        public Font font { get; set; }
        public GUIStyle box { get; set; }
        public GUIStyle label { get; set; }
        public GUIStyle button { get; set; }
        public GUIStyle textField { get; set; }
        public GUIStyle toggle { get; set; }
        public GUIStyle window { get; set; }
        public GUIStyle horizontalSlider { get; set; }
        public GUIStyle horizontalSliderThumb { get; set; }
        public GUIStyle verticalScrollbar { get; set; }
        public GUIStyle scrollView { get; set; }
    }

    public struct Matrix4x4
    {
        public static Matrix4x4 identity => default;
        public static Matrix4x4 TRS(Vector3 pos, Quaternion q, Vector3 s) => default;
        public static Matrix4x4 Scale(Vector3 vector) => default;
        public static Matrix4x4 Translate(Vector3 vector) => default;
        public static Matrix4x4 operator *(Matrix4x4 lhs, Matrix4x4 rhs) => lhs;
    }

    public static class GUI
    {
        public static GUISkin skin { get; set; }
        public static Color color { get; set; }
        public static Color backgroundColor { get; set; }
        public static Color contentColor { get; set; }
        public static bool enabled { get; set; }
        public static bool changed { get; set; }
        public static int depth { get; set; }
        public static Matrix4x4 matrix { get; set; }
        public static string tooltip { get; set; }
        public static void Label(Rect position, string text) { }
        public static void Label(Rect position, Texture image) { }
        public static void Label(Rect position, GUIContent content) { }
        public static void Label(Rect position, string text, GUIStyle style) { }
        public static void Label(Rect position, Texture image, GUIStyle style) { }
        public static void Label(Rect position, GUIContent content, GUIStyle style) { }
        public static void Box(Rect position, string text) { }
        public static void Box(Rect position, Texture image) { }
        public static void Box(Rect position, GUIContent content) { }
        public static void Box(Rect position, string text, GUIStyle style) { }
        public static void Box(Rect position, Texture image, GUIStyle style) { }
        public static void Box(Rect position, GUIContent content, GUIStyle style) { }
        public static bool Button(Rect position, string text) => false;
        public static bool Button(Rect position, Texture image) => false;
        public static bool Button(Rect position, GUIContent content) => false;
        public static bool Button(Rect position, string text, GUIStyle style) => false;
        public static bool Button(Rect position, Texture image, GUIStyle style) => false;
        public static bool Button(Rect position, GUIContent content, GUIStyle style) => false;
        public static bool Toggle(Rect position, bool value, string text) => false;
        public static bool Toggle(Rect position, bool value, string text, GUIStyle style) => false;
        public static float HorizontalSlider(Rect position, float value, float leftValue, float rightValue) => 0f;
        public static void DrawTexture(Rect position, Texture image) { }
        public static void DrawTexture(Rect position, Texture image, ScaleMode scaleMode) { }
        public static void DrawTexture(Rect position, Texture image, ScaleMode scaleMode, bool alphaBlend) { }
        public static void DrawTexture(Rect position, Texture image, ScaleMode scaleMode, bool alphaBlend, float imageAspect) { }
        public static void DrawTextureWithTexCoords(Rect position, Texture image, Rect texCoords) { }
        public static void DrawTextureWithTexCoords(Rect position, Texture image, Rect texCoords, bool alphaBlend) { }
        public static void BeginGroup(Rect position) { }
        public static void BeginGroup(Rect position, GUIStyle style) { }
        public static void EndGroup() { }
        public static void BeginClip(Rect position) { }
        public static void EndClip() { }
        public static Vector2 BeginScrollView(Rect position, Vector2 scrollPosition, Rect viewRect) => default;
        public static Vector2 BeginScrollView(Rect position, Vector2 scrollPosition, Rect viewRect, bool alwaysShowHorizontal, bool alwaysShowVertical) => default;
        public static Vector2 BeginScrollView(Rect position, Vector2 scrollPosition, Rect viewRect, GUIStyle horizontalScrollbar, GUIStyle verticalScrollbar) => default;
        public static void EndScrollView() { }
        public static void EndScrollView(bool handleScrollWheel) { }
        public static void SetNextControlName(string name) { }
        public static void FocusControl(string name) { }
    }

    public sealed class GUILayoutOption { }

    public static class GUILayout
    {
        public static GUILayoutOption Width(float width) => null;
        public static GUILayoutOption Height(float height) => null;
        public static GUILayoutOption MinWidth(float minWidth) => null;
        public static GUILayoutOption MaxWidth(float maxWidth) => null;
        public static GUILayoutOption MinHeight(float minHeight) => null;
        public static GUILayoutOption MaxHeight(float maxHeight) => null;
        public static GUILayoutOption ExpandWidth(bool expand) => null;
        public static GUILayoutOption ExpandHeight(bool expand) => null;
        public static void Label(string text, params GUILayoutOption[] options) { }
        public static void Label(string text, GUIStyle style, params GUILayoutOption[] options) { }
        public static void Label(GUIContent content, GUIStyle style, params GUILayoutOption[] options) { }
        public static void Box(string text, params GUILayoutOption[] options) { }
        public static void Box(string text, GUIStyle style, params GUILayoutOption[] options) { }
        public static bool Button(string text, params GUILayoutOption[] options) => false;
        public static bool Button(string text, GUIStyle style, params GUILayoutOption[] options) => false;
        public static bool Button(GUIContent content, GUIStyle style, params GUILayoutOption[] options) => false;
        public static void Space(float pixels) { }
        public static void FlexibleSpace() { }
        public static void BeginHorizontal(params GUILayoutOption[] options) { }
        public static void BeginHorizontal(GUIStyle style, params GUILayoutOption[] options) { }
        public static void EndHorizontal() { }
        public static void BeginVertical(params GUILayoutOption[] options) { }
        public static void BeginVertical(GUIStyle style, params GUILayoutOption[] options) { }
        public static void EndVertical() { }
        public static void BeginArea(Rect screenRect) { }
        public static void BeginArea(Rect screenRect, GUIStyle style) { }
        public static void EndArea() { }
        public static Vector2 BeginScrollView(Vector2 scrollPosition, params GUILayoutOption[] options) => default;
        public static Vector2 BeginScrollView(Vector2 scrollPosition, bool alwaysShowHorizontal, bool alwaysShowVertical, params GUILayoutOption[] options) => default;
        public static Vector2 BeginScrollView(Vector2 scrollPosition, GUIStyle style, params GUILayoutOption[] options) => default;
        public static Vector2 BeginScrollView(Vector2 scrollPosition, bool alwaysShowHorizontal, bool alwaysShowVertical, GUIStyle horizontalScrollbar, GUIStyle verticalScrollbar, params GUILayoutOption[] options) => default;
        public static void EndScrollView() { }
    }

    public static class GUILayoutUtility
    {
        public static Rect GetRect(float width, float height) => default;
        public static Rect GetRect(float width, float height, params GUILayoutOption[] options) => default;
        public static Rect GetRect(GUIContent content, GUIStyle style, params GUILayoutOption[] options) => default;
        public static Rect GetLastRect() => default;
    }

    public static class GUIUtility
    {
        public static int hotControl { get; set; }
        public static int keyboardControl { get; set; }
        public static string systemCopyBuffer { get; set; }
        public static Vector2 ScreenToGUIPoint(Vector2 screenPoint) => default;
        public static Vector2 GUIToScreenPoint(Vector2 guiPoint) => default;
        public static void ScaleAroundPivot(Vector2 scale, Vector2 pivotPoint) { }
        public static void RotateAroundPivot(float angle, Vector2 pivotPoint) { }
        public static int GetControlID(FocusType focus) => 0;
    }

    public enum FocusType { Keyboard = 1, Passive = 2 }

    public class UnityException : Exception
    {
        public UnityException() { }
        public UnityException(string message) : base(message) { }
    }

    public static class PlayerPrefs
    {
        public static bool HasKey(string key) => false;
        public static int GetInt(string key) => 0;
        public static int GetInt(string key, int defaultValue) => 0;
        public static void SetInt(string key, int value) { }
        public static float GetFloat(string key) => 0f;
        public static float GetFloat(string key, float defaultValue) => 0f;
        public static void SetFloat(string key, float value) { }
        public static string GetString(string key) => null;
        public static string GetString(string key, string defaultValue) => null;
        public static void SetString(string key, string value) { }
        public static void DeleteKey(string key) { }
        public static void Save() { }
    }

    public static class ColorUtility
    {
        public static bool TryParseHtmlString(string htmlString, out Color color) { color = default; return false; }
        public static string ToHtmlStringRGB(Color color) => null;
        public static string ToHtmlStringRGBA(Color color) => null;
    }
}
