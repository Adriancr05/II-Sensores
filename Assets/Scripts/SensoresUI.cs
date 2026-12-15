using System.Text;
using UnityEngine;
using UnityEngine.Android;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Ejercicio 1: muestra en pantalla todos los sensores disponibles, la brújula y el GPS.
// Basta con añadirlo a un GameObject vacío: crea su propia UI.
// Requiere Active Input Handling = Both (usa InputSystem para los sensores e Input para GPS/brújula).
public class SensoresUI : MonoBehaviour
{
    private Text texto;
    private readonly StringBuilder sb = new StringBuilder();
    private bool locationStarted;

    private void Awake()
    {
        Screen.orientation = ScreenOrientation.Portrait;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
    }

    private void Start()
    {
        CrearUI();
        Input.compass.enabled = true; // la brújula no necesita permiso
        if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
            Permission.RequestUserPermission(Permission.FineLocation);
    }

    private void CrearUI()
    {
        var canvasGO = new GameObject("CanvasSensores", typeof(Canvas), typeof(CanvasScaler));
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        var fondo = new GameObject("Fondo", typeof(Image));
        fondo.transform.SetParent(canvasGO.transform, false);
        fondo.GetComponent<Image>().color = new Color(0, 0, 0, 0.85f);
        var frt = fondo.GetComponent<RectTransform>();
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = frt.offsetMax = Vector2.zero;

        var textGO = new GameObject("Valores", typeof(Text));
        textGO.transform.SetParent(canvasGO.transform, false);
        texto = textGO.GetComponent<Text>();
        texto.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        texto.color = Color.white;
        texto.alignment = TextAnchor.UpperLeft;
        texto.horizontalOverflow = HorizontalWrapMode.Wrap;
        texto.verticalOverflow = VerticalWrapMode.Truncate;
        texto.resizeTextForBestFit = true;
        texto.resizeTextMinSize = 12;
        texto.resizeTextMaxSize = 34;
        var rt = texto.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        // margen extra arriba para no quedar bajo la cámara/notch
        rt.offsetMin = new Vector2(30, 30);
        rt.offsetMax = new Vector2(-30, -90);
    }

    private void Update()
    {
        if (!locationStarted && Permission.HasUserAuthorizedPermission(Permission.FineLocation))
        {
            Input.location.Start(1f, 1f);
            locationStarted = true;
        }

        sb.Clear();
        int sensores = 0;
        foreach (var device in InputSystem.devices)
        {
            if (!(device is Sensor)) continue;
            sensores++;
            // Android los deshabilita al perder el foco (p. ej. diálogo de permisos): se reactivan.
            if (!device.enabled) InputSystem.EnableDevice(device);
            sb.Append("<b>").Append(device.displayName ?? device.name).AppendLine("</b>");
            foreach (var control in device.children)
                sb.AppendLine($"   {control.name}: {Formatear(control.ReadValueAsObject())}");
        }
        if (sensores == 0) sb.AppendLine("No se ha detectado ningún sensor (¿ejecutando en el ordenador?)");

        sb.AppendLine();
        sb.AppendLine($"<b>Brújula</b>: norte real {Input.compass.trueHeading:F1}°  magnético {Input.compass.magneticHeading:F1}°");
        sb.AppendLine($"<b>GPS</b>: {Input.location.status}");
        if (Input.location.status == LocationServiceStatus.Running)
        {
            var d = Input.location.lastData;
            sb.AppendLine($"   lat {d.latitude:F6}  lon {d.longitude:F6}");
            sb.AppendLine($"   alt {d.altitude:F1} m  precisión {d.horizontalAccuracy:F1} m");
        }
        else if (!Input.location.isEnabledByUser)
            sb.AppendLine("   Activa la ubicación del móvil");

        texto.supportRichText = true;
        texto.text = sb.ToString();
    }

    private static string Formatear(object valor)
    {
        switch (valor)
        {
            case Vector3 v: return $"({v.x:F3}, {v.y:F3}, {v.z:F3})";
            case Quaternion q: return $"({q.x:F3}, {q.y:F3}, {q.z:F3}, {q.w:F3})";
            case float f: return f.ToString("F3");
            default: return valor?.ToString() ?? "-";
        }
    }

    private void OnDisable()
    {
        foreach (var device in InputSystem.devices)
            if (device is Sensor && device.enabled) InputSystem.DisableDevice(device);
        if (locationStarted) Input.location.Stop();
        Input.compass.enabled = false;
        locationStarted = false;
    }
}
