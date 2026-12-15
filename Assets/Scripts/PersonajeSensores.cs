using System.Collections;
using UnityEngine;
using UnityEngine.Android;
using UnityEngine.InputSystem;

// Ejercicio 2. Se añade al personaje (con su Animator).
// Parámetros del Animator: int "Direccion", bool "Muerto", trigger "Attack", trigger "Jump".
// Direccion: 0 Idle, 1 Forward, 2 Backward, 3 Left, 4 Right, 5 ForwardLeft, 6 ForwardRight.
// Requiere Active Input Handling = Both (InputSystem para acelerómetro/pantalla, Input para GPS/brújula).
public class PersonajeSensores : MonoBehaviour
{
    [SerializeField] private Animator animator;

    [Header("Movimiento")]
    [SerializeField] private float velocidadMaxima = 4f;
    [SerializeField] private float zonaMuerta = 0.1f;
    [Tooltip("Desmarcado: la posición neutra es el móvil plano (eje y). Marcado: móvil vertical, usando -z como dice el enunciado.")]
    [SerializeField] private bool usarEjeZ = false;
    [SerializeField] private float suavizadoGiro = 5f;
    [Tooltip("trueHeading se mide respecto a la parte superior del móvil en vertical. " +
             "En horizontal izquierda la parte superior de la pantalla es el lado derecho del móvil: -90.")]
    [SerializeField] private float offsetBrujula = -90f;

    [Header("Rango GPS válido")]
    [Tooltip("Marcado: el rango se centra en la primera lectura del GPS (± margenMetros). " +
             "Desmarcado: se usan los límites fijos de abajo.")]
    [SerializeField] private bool rangoDesdeInicio = true;
    [SerializeField] private float margenMetros = 100f;
    [SerializeField] private float latitudMin = 28.481f;
    [SerializeField] private float latitudMax = 28.486f;
    [SerializeField] private float longitudMin = -16.319f;
    [SerializeField] private float longitudMax = -16.314f;
    [SerializeField] private float segundosHastaMorir = 5f;

    [Header("Salto")]
    [Tooltip("Pico de aceleración vertical, en g.")]
    [SerializeField] private float umbralSalto = 0.6f;
    [SerializeField] private float esperaEntreSaltos = 1f;

    [Tooltip("La animación del pack no sube al personaje: la altura se da por código.")]
    [SerializeField] private float alturaSalto = 0.9f;
    [SerializeField] private float impulsoSalto = 0.15f;
    [SerializeField] private float tiempoEnElAire = 0.7f;

    [Header("Depuración")]
    [SerializeField] private bool mostrarDatos = true;

    private static readonly int Direccion = Animator.StringToHash("Direccion");
    private static readonly int Muerto = Animator.StringToHash("Muerto");
    private static readonly int Attack = Animator.StringToHash("Attack");
    private static readonly int Jump = Animator.StringToHash("Jump");

    private Vector3 gravedad;
    private Vector3 offsetCamara;
    private bool gravedadLista;
    private bool locationStarted;
    private bool rangoListo;
    private bool saltando;
    private float tiempoFuera;
    private float proximoSalto;
    private float rumbo;
    private Vector3 ultimaLectura;
    private GUIStyle estilo;

    private void Awake()
    {
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        if (animator == null) animator = GetComponentInChildren<Animator>();
        animator.applyRootMotion = false;
        animator.fireEvents = false; // eventos del pack para sus propios scripts
    }

    private void Start()
    {
        if (Camera.main != null) offsetCamara = Camera.main.transform.position - transform.position;
        Input.compass.enabled = true; // la brújula no necesita permiso
        if (!rangoDesdeInicio) rangoListo = true;
        if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
            Permission.RequestUserPermission(Permission.FineLocation);
    }

    // La cámara sigue al personaje sin girar con él.
    private void LateUpdate()
    {
        if (Camera.main != null) Camera.main.transform.position = transform.position + offsetCamara;
    }

    private void OnDisable()
    {
        if (Accelerometer.current != null && Accelerometer.current.enabled)
            InputSystem.DisableDevice(Accelerometer.current);
        if (locationStarted) Input.location.Stop();
        Input.compass.enabled = false;
        locationStarted = false;
    }

    private void Update()
    {
        IniciarSensores();
        MirarAlNorte();

        bool fuera = FueraDeRango();
#if UNITY_EDITOR
        fuera |= SimularEditor();
#endif
        tiempoFuera = fuera ? tiempoFuera + Time.deltaTime : 0f;
        bool muerto = tiempoFuera > segundosHastaMorir;
        animator.SetBool(Muerto, muerto);

        ultimaLectura = Accelerometer.current != null && Accelerometer.current.enabled
            ? Accelerometer.current.acceleration.ReadValue()
            : Vector3.zero;
        DetectarSalto(ultimaLectura, !fuera);

        bool sinAcelerometro = !gravedadLista;
#if UNITY_EDITOR
        sinAcelerometro = false;
#endif
        if (fuera || sinAcelerometro)
        {
            animator.SetInteger(Direccion, 0);
            return;
        }

        float x = Filtrar(gravedad.x);
        float z = Filtrar(usarEjeZ ? -gravedad.z : gravedad.y);

#if UNITY_EDITOR
        var teclas = Keyboard.current;
        if (teclas != null)
        {
            x = (teclas.rightArrowKey.isPressed ? 1f : 0f) - (teclas.leftArrowKey.isPressed ? 1f : 0f);
            z = (teclas.upArrowKey.isPressed ? 1f : 0f) - (teclas.downArrowKey.isPressed ? 1f : 0f);
            if (teclas.spaceKey.wasPressedThisFrame) Saltar();
        }
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            animator.SetTrigger(Attack);
#endif

        Vector3 movimiento = Vector3.ClampMagnitude(new Vector3(x, 0f, z), 1f);
        transform.Translate(movimiento * (velocidadMaxima * Time.deltaTime), Space.Self);
        animator.SetInteger(Direccion, CalcularDireccion(x, z));

        if (TocoPantalla()) animator.SetTrigger(Attack);
    }

    private static bool TocoPantalla()
    {
        var pantalla = Touchscreen.current;
        if (pantalla != null && pantalla.primaryTouch.press.wasPressedThisFrame) return true;
        return Input.touchCount > 0 && Input.GetTouch(0).phase == UnityEngine.TouchPhase.Began;
    }

    private void IniciarSensores()
    {
        // Android deshabilita los sensores al perder el foco (p. ej. con el diálogo de permisos).
        if (Accelerometer.current != null && !Accelerometer.current.enabled)
            InputSystem.EnableDevice(Accelerometer.current);

        if (!locationStarted && Permission.HasUserAuthorizedPermission(Permission.FineLocation))
        {
            Input.location.Start(1f, 1f);
            locationStarted = true;
        }
    }

    private void MirarAlNorte()
    {
        if (!Input.compass.enabled || Input.compass.timestamp <= 0) return;
        // trueHeading necesita el GPS en marcha; sin él se usa el rumbo magnético.
        rumbo = Input.location.status == LocationServiceStatus.Running
            ? Input.compass.trueHeading
            : Input.compass.magneticHeading;
        var objetivo = Quaternion.Euler(0f, -(rumbo + offsetBrujula), 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, objetivo, suavizadoGiro * Time.deltaTime);
    }

#if UNITY_EDITOR
    private float rumboSimulado;
    private bool fueraSimulado;

    // Pruebas en el editor: Q/E giran el "móvil" y O alterna dentro/fuera del rango GPS.
    private bool SimularEditor()
    {
        var teclas = Keyboard.current;
        if (teclas == null) return false;
        if (teclas.qKey.isPressed) rumboSimulado -= 90f * Time.deltaTime;
        if (teclas.eKey.isPressed) rumboSimulado += 90f * Time.deltaTime;
        transform.rotation = Quaternion.Slerp(transform.rotation,
            Quaternion.Euler(0f, -rumboSimulado, 0f), suavizadoGiro * Time.deltaTime);
        if (teclas.oKey.wasPressedThisFrame) fueraSimulado = !fueraSimulado;
        return fueraSimulado;
    }
#endif

    // Sin señal GPS todavía no se considera fuera de rango.
    private bool FueraDeRango()
    {
        if (Input.location.status != LocationServiceStatus.Running) return false;
        var d = Input.location.lastData;
        if (d.timestamp <= 0) return false;

        if (!rangoListo)
        {
            float dLat = margenMetros / 111320f;
            float dLon = margenMetros / (111320f * Mathf.Cos(d.latitude * Mathf.Deg2Rad));
            latitudMin = d.latitude - dLat;
            latitudMax = d.latitude + dLat;
            longitudMin = d.longitude - dLon;
            longitudMax = d.longitude + dLon;
            rangoListo = true;
        }

        return d.latitude < latitudMin || d.latitude > latitudMax ||
               d.longitude < longitudMin || d.longitude > longitudMax;
    }

    // Filtro paso bajo para la inclinación; lo que sobra es el golpe.
    private void DetectarSalto(Vector3 lectura, bool permitido)
    {
        if (lectura == Vector3.zero) return;
        if (!gravedadLista)
        {
            gravedad = lectura;
            gravedadLista = true;
            return;
        }

        float vertical = Vector3.Dot(lectura - gravedad, gravedad.normalized);
        if (permitido && vertical > umbralSalto && Time.time >= proximoSalto)
        {
            Saltar();
            proximoSalto = Time.time + esperaEntreSaltos;
        }
        gravedad = Vector3.Lerp(gravedad, lectura, 1f - Mathf.Exp(-8f * Time.deltaTime));
    }

    private void Saltar()
    {
        if (saltando || animator.GetBool(Muerto)) return;
        animator.SetTrigger(Jump);
        StartCoroutine(ArcoSalto());
    }

    private IEnumerator ArcoSalto()
    {
        saltando = true;
        var modelo = animator.transform;
        Vector3 suelo = modelo.localPosition;
        yield return new WaitForSeconds(impulsoSalto);
        for (float t = 0f; t < tiempoEnElAire; t += Time.deltaTime)
        {
            float p = t / tiempoEnElAire;
            modelo.localPosition = suelo + Vector3.up * (4f * alturaSalto * p * (1f - p));
            yield return null;
        }
        modelo.localPosition = suelo;
        saltando = false;
    }

    private float Filtrar(float valor) => Mathf.Abs(valor) < zonaMuerta ? 0f : valor;

    private static int CalcularDireccion(float x, float z)
    {
        if (z > 0f) return x < 0f ? 5 : x > 0f ? 6 : 1;
        if (z < 0f) return 2;
        return x < 0f ? 3 : x > 0f ? 4 : 0;
    }

    private void OnGUI()
    {
        if (!mostrarDatos) return;
        if (estilo == null)
            estilo = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(14, Screen.height / 40) };
        var d = Input.location.lastData;
        string texto =
            $"Acelerómetro: {ultimaLectura:F2}\n" +
            $"Rumbo: {rumbo:F0}°  (offset {offsetBrujula:F0}°)\n" +
            $"GPS: {Input.location.status}  {d.latitude:F5}, {d.longitude:F5}\n" +
            $"Rango: lat [{latitudMin:F5}, {latitudMax:F5}]  lon [{longitudMin:F5}, {longitudMax:F5}]\n" +
            $"Fuera: {tiempoFuera:F1} s";
        GUI.Label(new Rect(20, 20, Screen.width - 40, Screen.height / 3f), texto, estilo);
    }
}
