using UnityEngine;

//Música y efectos de sonido (todos sintetizados por el constructor del proyecto).
//Vive en Resources/Sonido.prefab y se conserva entre escenas.
public class Sonido : MonoBehaviour {

	static Sonido instancia;
	public static Sonido I {
		get {
			if (instancia == null) {
				var p = Resources.Load<Sonido>("Sonido");
				if (p == null) return null;
				Instantiate(p).name = "Sonido";
			}
			return instancia;
		}
	}

	[Header("Música")]
	public AudioClip mMenu, mMejoras, mJefe, mFinal, mGraduacion, mDerrota;
	public AudioClip[] mZonas;

	[Header("Efectos")]
	public AudioClip sDisparo, sGolpe, sMuerteEnemigo, sDanoJugador, sEsquiva, sMoneda, sCurar, sPuertaCierra, sPuertaAbre,
		sAviso, sExplosion, sDisparoEnemigo, sJefeAparece, sJefeDerrotado, sEscudo, sOnda, sLibro, sPaquete, sLlaves, sTarea,
		sBoton, sCompra, sError, sNivel, sCampana, sAplausos;

	public float volumenMusica = 0.55f;
	public float volumenEfectos = 0.8f;

	AudioSource musica;
	AudioSource[] canales;
	int siguiente;
	AudioClip pedida;
	float fundido = 1f;

	void Awake() {
		if (instancia != null && instancia != this) { Destroy(gameObject); return; }
		instancia = this;
		DontDestroyOnLoad(gameObject);
		musica = gameObject.AddComponent<AudioSource>();
		musica.loop = true;
		musica.playOnAwake = false;
		canales = new AudioSource[10];
		for (int i = 0; i < canales.Length; i++) {
			canales[i] = gameObject.AddComponent<AudioSource>();
			canales[i].playOnAwake = false;
		}
	}

	public static void Musica(AudioClip clip) {
		var s = I;
		if (s == null || clip == null) return;
		if (s.musica.clip == clip && s.musica.isPlaying) return;
		s.pedida = clip;
	}

	public static void Efecto(AudioClip clip, float volumen = 1f, float variacion = 0.05f) {
		var s = I;
		if (s == null || clip == null) return;
		var c = s.canales[s.siguiente];
		s.siguiente = (s.siguiente + 1) % s.canales.Length;
		c.pitch = 1f + Random.Range(-variacion, variacion);
		c.volume = volumen * s.volumenEfectos;
		c.clip = clip;
		c.Play();
	}

	void Update() {
		//cambio de música con un fundido corto
		float dt = Time.unscaledDeltaTime;
		if (pedida != null) {
			fundido -= dt * 3f;
			if (fundido <= 0f || !musica.isPlaying) {
				musica.clip = pedida;
				musica.Play();
				pedida = null;
				fundido = 0f;
			}
		} else fundido = Mathf.Min(1f, fundido + dt * 2f);
		musica.volume = volumenMusica * Mathf.Clamp01(fundido);
	}
}
