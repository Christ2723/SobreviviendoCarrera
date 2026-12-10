using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

//Menú principal: Jugar, Controles y Salir
public class Menu : MonoBehaviour {

	public Button jugar, controles, salir, cerrarControles;
	public GameObject panelControles;
	public TextoPixel record;

	void Start() {
		Time.timeScale = 1f;
		Cursor.visible = true;
		Sonido.Musica(Sonido.I?.mMenu);
		jugar.onClick.AddListener(Jugar);
		controles.onClick.AddListener(Controles);
		salir.onClick.AddListener(Salir);
		if (cerrarControles != null) cerrarControles.onClick.AddListener(Controles);
		panelControles.SetActive(false);
		//en la versión web no hay a dónde salir: se cierra la pestaña
		if (Application.platform == RuntimePlatform.WebGLPlayer) salir.gameObject.SetActive(false);
		var d = Progreso.D;
		if (record != null) record.text = "Monedas: " + d.monedas + "   ·   Intentos: " + d.partidas + "   ·   Graduaciones: " + d.graduaciones;
		//los tres protagonistas en la plaza
		var dio = Diorama.I;
		if (dio != null) {
			var b = Biblioteca.I;
			var c = dio.sala.CentroMundo;
			for (int i = 0; i < 3; i++) {
				var f = Figura.Crear(b.personajes[i].quietoFrente, c + Iso.Derecha * (i - 1) * 1.4f - Iso.Arriba * 1.2f);
				f.voltear = i == 0;
			}
		}
	}

	void Update() {
		if (panelControles.activeSelf && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))) Controles();
	}

	public void Jugar() {
		Sonido.Efecto(Sonido.I?.sBoton, 0.7f, 0f);
		Escenas.Cargar(Escenas.MEJORAS);
	}

	public void Controles() {
		Sonido.Efecto(Sonido.I?.sBoton, 0.7f, 0f);
		panelControles.SetActive(!panelControles.activeSelf);
	}

	public void Salir() {
		Sonido.Efecto(Sonido.I?.sBoton, 0.7f, 0f);
		Progreso.Guardar();
		Application.Quit();
#if UNITY_EDITOR
		if (!Application.isBatchMode) UnityEditor.EditorApplication.isPlaying = false;
#endif
	}
}
