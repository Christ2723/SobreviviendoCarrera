using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

//Efectos de sonido y música sintetizados aquí (composiciones originales, estilo chiptune con aire dominicano)
public static partial class ConstructorProyecto {

	const int HZ = 22050;

	// ------------------------------------------------ WAV

	static AudioClip GuardarClip(string nombre, float[] datos, bool musica, float volumen = 0.9f) {
		float pico = datos.Max(m => Mathf.Abs(m));
		float escala = pico > 0f ? volumen / pico : 1f;
		Directory.CreateDirectory("Assets/Audio");
		string ruta = "Assets/Audio/" + nombre + ".wav";
		using (var bw = new BinaryWriter(File.Create(ruta))) {
			int bytes = datos.Length * 2;
			bw.Write("RIFF".ToCharArray());
			bw.Write(36 + bytes);
			bw.Write("WAVE".ToCharArray());
			bw.Write("fmt ".ToCharArray());
			bw.Write(16);
			bw.Write((short)1);
			bw.Write((short)1);
			bw.Write(HZ);
			bw.Write(HZ * 2);
			bw.Write((short)2);
			bw.Write((short)16);
			bw.Write("data".ToCharArray());
			bw.Write(bytes);
			foreach (float m in datos) bw.Write((short)(Mathf.Clamp(m * escala, -1f, 1f) * short.MaxValue));
		}
		AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceSynchronousImport);
		var imp = (AudioImporter)AssetImporter.GetAtPath(ruta);
		var conf = imp.defaultSampleSettings;
		conf.loadType = musica ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
		conf.compressionFormat = AudioCompressionFormat.Vorbis;
		conf.quality = musica ? 0.5f : 0.75f;
		imp.defaultSampleSettings = conf;
		imp.SaveAndReimport();
		return AssetDatabase.LoadAssetAtPath<AudioClip>(ruta);
	}

	static float Seno(float f, float t) => Mathf.Sin(2f * Mathf.PI * f * t);
	static float Diente(float fase) => 2f * (fase - Mathf.Floor(fase + 0.5f));
	static float Cuadrada(float fase, float ciclo = 0.5f) => (fase - Mathf.Floor(fase)) < ciclo ? 1f : -1f;
	static float Triangulo(float fase) => 4f * Mathf.Abs(fase - Mathf.Floor(fase + 0.5f)) - 1f;
	static float Midi(int nota) => 440f * Mathf.Pow(2f, (nota - 69) / 12f);

	static AudioClip Efecto(string nombre, float segundos, Func<float, System.Random, float> muestra, float volumen = 0.9f) {
		var r = new System.Random(nombre.Length * 7919 + nombre[0]);
		int n = (int)(segundos * HZ);
		var d = new float[n];
		for (int i = 0; i < n; i++) d[i] = muestra(i / (float)HZ, r);
		int f = Mathf.Min(300, n / 4);
		for (int i = 0; i < f; i++) d[n - 1 - i] *= i / (float)f;
		return GuardarClip(nombre, d, false, volumen);
	}

	class PasoBajo {
		float y;
		readonly float a;
		public PasoBajo(float corte) => a = 1f - Mathf.Exp(-2f * Mathf.PI * corte / HZ);
		public float this[float x] => y += a * (x - y);
	}

	static float R(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);

	// ------------------------------------------------ Efectos

	static void CrearEfectos(Sonido s) {
		float fase = 0f;
		s.sDisparo = Efecto("Disparo", 0.16f, (t, r) => {
			fase += Mathf.Lerp(1500f, 520f, t / 0.16f) / HZ;
			return (Cuadrada(fase, 0.3f) * 0.35f + Mathf.Sin(fase * 2f * Mathf.PI) * 0.5f) * Mathf.Exp(-t * 16f);
		}, 0.55f);

		var pbGolpe = new PasoBajo(2200f);
		s.sGolpe = Efecto("Golpe", 0.14f, (t, r) => pbGolpe[R(r)] * Mathf.Exp(-t * 35f) * 1.6f + Seno(240f, t) * Mathf.Exp(-t * 30f) * 0.6f, 0.6f);

		float faseMuerte = 0f;
		s.sMuerteEnemigo = Efecto("MuerteEnemigo", 0.4f, (t, r) => {
			faseMuerte += Mathf.Lerp(900f, 80f, t / 0.4f) / HZ;
			float bits = Cuadrada(faseMuerte * (1f + ((int)(t * 40f) % 3) * 0.5f), 0.5f);
			return bits * 0.45f * Mathf.Exp(-t * 6f) + R(r) * Mathf.Exp(-t * 18f) * 0.4f;
		}, 0.7f);

		float faseDano = 0f;
		var pbDano = new PasoBajo(1400f);
		s.sDanoJugador = Efecto("DanoJugador", 0.35f, (t, r) => {
			faseDano += Mathf.Lerp(320f, 110f, t / 0.35f) / HZ;
			return pbDano[Diente(faseDano) + R(r) * 0.5f] * Mathf.Exp(-t * 8f) * 1.5f;
		});

		var pbEsquiva = new PasoBajo(1200f);
		s.sEsquiva = Efecto("Esquiva", 0.22f, (t, r) => {
			float env = Mathf.Sin(Mathf.Clamp01(t / 0.22f) * Mathf.PI);
			return (R(r) - pbEsquiva[R(r)]) * env * 0.8f;
		}, 0.45f);

		s.sMoneda = Efecto("Moneda", 0.3f, (t, r) => {
			float f = t < 0.06f ? Midi(83) : Midi(88);
			return (Cuadrada(t * f, 0.5f) * 0.3f + Seno(f, t) * 0.4f) * Mathf.Exp(-(t < 0.06f ? t : t - 0.06f) * 10f);
		}, 0.45f);

		s.sCurar = Efecto("Curar", 0.7f, (t, r) => {
			int paso = Mathf.Min(3, (int)(t / 0.1f));
			int[] notas = { 72, 76, 79, 84 };
			float tl = t - paso * 0.1f;
			float f = Midi(notas[paso]);
			return (Seno(f, t) + Triangulo(t * f) * 0.4f) * Mathf.Exp(-tl * 5f) * 0.5f;
		}, 0.6f);

		var pbPuerta = new PasoBajo(500f);
		s.sPuertaCierra = Efecto("PuertaCierra", 0.6f, (t, r) =>
			pbPuerta[R(r)] * Mathf.Exp(-t * 9f) * 2.5f + Cuadrada(t * 110f, 0.5f) * 0.25f * Mathf.Exp(-t * 4f) * (Mathf.Sin(t * 60f) > 0f ? 1f : 0.4f));

		s.sPuertaAbre = Efecto("PuertaAbre", 0.6f, (t, r) => {
			int paso = Mathf.Min(2, (int)(t / 0.12f));
			int[] notas = { 67, 71, 74 };
			float tl = t - paso * 0.12f;
			return Cuadrada(t * Midi(notas[paso]), 0.25f) * 0.35f * Mathf.Exp(-tl * 7f);
		}, 0.55f);

		s.sAviso = Efecto("Aviso", 0.25f, (t, r) => (Seno(1046f, t) + Cuadrada(t * 1046f, 0.5f) * 0.2f) * (t < 0.08f || (t > 0.12f && t < 0.2f) ? 1f : 0f) * 0.5f, 0.4f);

		var pbExplosion = new PasoBajo(600f);
		s.sExplosion = Efecto("Explosion", 0.9f, (t, r) =>
			pbExplosion[R(r)] * 3f * Mathf.Exp(-t * 4f) + Seno(Mathf.Lerp(90f, 40f, t), t) * Mathf.Exp(-t * 5f) * 0.6f);

		float faseEnemigo = 0f;
		s.sDisparoEnemigo = Efecto("DisparoEnemigo", 0.2f, (t, r) => {
			faseEnemigo += Mathf.Lerp(700f, 260f, t / 0.2f) / HZ;
			return Cuadrada(faseEnemigo, 0.5f) * 0.4f * Mathf.Exp(-t * 14f);
		}, 0.4f);

		float faseJefe = 0f;
		var pbJefe = new PasoBajo(900f);
		s.sJefeAparece = Efecto("JefeAparece", 1.8f, (t, r) => {
			float f = 55f + Mathf.Sin(t * 6f) * 3f;
			faseJefe += f / HZ;
			float acorde = (Diente(t * Midi(48)) + Diente(t * Midi(51)) * 0.8f + Diente(t * Midi(55)) * 0.7f) * Mathf.Min(1f, t * 3f) * Mathf.Exp(-t * 1.2f);
			return pbJefe[Diente(faseJefe) + acorde * 0.6f] * 1.6f + (t < 0.15f ? R(r) * (0.15f - t) * 4f : 0f);
		});

		s.sJefeDerrotado = Efecto("JefeDerrotado", 2.2f, (t, r) => {
			float s1 = t < 0.8f ? Cuadrada(t * Mathf.Lerp(600f, 60f, t / 0.8f), 0.5f) * 0.3f * (1f - t / 0.8f) : 0f;
			int[] notas = { 72, 76, 79, 84 };
			float s2 = 0f;
			for (int i = 0; i < 4; i++) {
				float tl = t - 0.8f - i * 0.12f;
				if (tl > 0f) s2 += (Cuadrada(tl * Midi(notas[i]), 0.25f) * 0.2f + Seno(Midi(notas[i]), tl) * 0.3f) * Mathf.Exp(-tl * (i == 3 ? 1.5f : 5f));
			}
			return s1 + s2 + R(r) * Mathf.Exp(-t * 6f) * 0.3f;
		});

		s.sEscudo = Efecto("Escudo", 0.7f, (t, r) =>
			(Seno(660f + Mathf.Sin(t * 40f) * 30f, t) + Seno(990f, t) * 0.5f) * Mathf.Min(1f, t * 10f) * Mathf.Exp(-t * 3f) * 0.5f, 0.5f);

		float faseOnda = 0f;
		s.sOnda = Efecto("Onda", 0.6f, (t, r) => {
			faseOnda += Mathf.Lerp(200f, 900f, t / 0.6f) / HZ;
			return (Seno(1f, faseOnda) * 0f + Mathf.Sin(faseOnda * 2f * Mathf.PI) * 0.5f + Triangulo(faseOnda * 2f) * 0.2f) * Mathf.Sin(t / 0.6f * Mathf.PI);
		}, 0.5f);

		var pbLibro = new PasoBajo(800f);
		s.sLibro = Efecto("Libro", 0.25f, (t, r) => pbLibro[R(r)] * Mathf.Exp(-t * 18f) * 2.5f + R(r) * Mathf.Exp(-t * 60f) * 0.3f, 0.6f);

		s.sPaquete = Efecto("Paquete", 0.18f, (t, r) => Cuadrada(t * (t < 0.06f ? 1320f : t < 0.12f ? 1760f : 2093f), 0.25f) * 0.35f * Mathf.Exp(-t * 8f), 0.4f);

		s.sLlaves = Efecto("Llaves", 0.25f, (t, r) => (R(r) * Mathf.Exp(-t * 50f) + Seno(1800f, t) * Mathf.Exp(-t * 25f) * 0.5f + Seno(2600f, t) * Mathf.Exp(-t * 30f) * 0.3f), 0.55f);

		s.sTarea = Efecto("Tarea", 0.3f, (t, r) => (Seno(1568f, t) + Seno(2093f, t) * (t > 0.07f ? 1f : 0f)) * Mathf.Exp(-t * 9f) * 0.5f, 0.45f);

		s.sBoton = Efecto("Boton", 0.1f, (t, r) => Cuadrada(t * (t < 0.04f ? 880f : 1320f), 0.25f) * Mathf.Exp(-t * 25f), 0.45f);

		s.sCompra = Efecto("Compra", 0.55f, (t, r) => {
			float a = Seno(Midi(84), t) * Mathf.Exp(-t * 6f);
			float tl = t - 0.09f;
			float b = tl > 0f ? Seno(Midi(91), tl) * Mathf.Exp(-tl * 4f) : 0f;
			return (a + b) * 0.5f + R(r) * Mathf.Exp(-t * 70f) * 0.4f;
		}, 0.55f);

		s.sError = Efecto("Error", 0.3f, (t, r) => Cuadrada(t * 140f, 0.5f) * 0.4f * (t < 0.12f || t > 0.16f ? 1f : 0f), 0.4f);

		s.sNivel = Efecto("Nivel", 1.6f, (t, r) => {
			int[] notas = { 60, 64, 67, 72, 72, 76, 79 };
			float[] inicio = { 0f, 0.13f, 0.26f, 0.39f, 0.8f, 0.8f, 0.8f };
			float m = 0f;
			for (int i = 0; i < notas.Length; i++) {
				float tl = t - inicio[i];
				if (tl < 0f) continue;
				float f = Midi(notas[i]);
				m += (Cuadrada(t * f, 0.25f) * 0.3f + Seno(f, t) * 0.5f) * Mathf.Min(1f, tl * 40f) * Mathf.Exp(-tl * (i >= 4 ? 1.8f : 6f)) * 0.4f;
			}
			return m;
		});

		s.sCampana = Efecto("Campana", 2.2f, (t, r) =>
			(Seno(784f, t) + Seno(784f * 2.76f, t) * 0.35f + Seno(784f * 5.4f, t) * 0.12f) * Mathf.Exp(-t * 1.8f) * 0.6f);

		var pbAplauso = new PasoBajo(3000f);
		var golpes = new float[90];
		var rr = new System.Random(5);
		for (int i = 0; i < golpes.Length; i++) golpes[i] = (float)rr.NextDouble() * 3.2f;
		s.sAplausos = Efecto("Aplausos", 3.6f, (t, r) => {
			float a = 0f;
			foreach (float g in golpes) {
				float tl = t - g;
				if (tl >= 0f && tl < 0.04f) a += Mathf.Exp(-tl * 120f);
			}
			float env = Mathf.Min(1f, t * 3f) * (t > 2.6f ? Mathf.Exp(-(t - 2.6f) * 3f) : 1f);
			return pbAplauso[R(r)] * (0.25f + a) * env * 1.4f;
		}, 0.7f);
	}

	// ------------------------------------------------ Música

	class Pista {
		public readonly float[] d;
		public readonly float pulso;
		public Pista(float bpm, int compases) {
			pulso = 60f / bpm;
			d = new float[(int)(pulso * 4f * compases * HZ)];
		}

		public void Nota(float inicioPulsos, float duracionPulsos, Func<float, float, float> instrumento, float volumen, int nota) {
			float f = Midi(nota);
			int a = (int)(inicioPulsos * pulso * HZ);
			float dur = duracionPulsos * pulso;
			int n = (int)((dur + 0.25f) * HZ);
			for (int i = 0; i < n; i++) {
				int k = (a + i) % d.Length;
				float t = i / (float)HZ;
				float env = t < dur ? 1f : Mathf.Exp(-(t - dur) * 18f);
				d[k] += instrumento(t, f) * env * volumen;
			}
		}

		public void Golpe(float inicioPulsos, Func<float, float> sonido, float volumen, float largo = 0.4f) {
			int a = (int)(inicioPulsos * pulso * HZ);
			int n = (int)(largo * HZ);
			for (int i = 0; i < n; i++) d[(a + i) % d.Length] += sonido(i / (float)HZ) * volumen;
		}
	}

	static readonly System.Random azar = new System.Random(7);
	static float N() => (float)(azar.NextDouble() * 2.0 - 1.0);

	static float Bombo(float t) => Seno(Mathf.Lerp(140f, 45f, Mathf.Clamp01(t * 16f)), t) * Mathf.Exp(-t * 10f);
	static float Caja(float t) => N() * Mathf.Exp(-t * 24f) * 0.7f + Seno(190f, t) * Mathf.Exp(-t * 28f) * 0.5f;
	static float Platillo(float t) => N() * Mathf.Exp(-t * 70f) * 0.45f;
	static float Guira(float t) => N() * Mathf.Exp(-t * 45f) * 0.5f * (1f + Mathf.Sin(t * 9000f) * 0.3f);
	static float Tambora(float t) => Seno(Mathf.Lerp(190f, 120f, Mathf.Clamp01(t * 10f)), t) * Mathf.Exp(-t * 12f);
	static float Parche(float t) => N() * Mathf.Exp(-t * 60f) * 0.6f + Seno(420f, t) * Mathf.Exp(-t * 40f) * 0.5f;
	static float Timbal(float t) => Seno(Mathf.Lerp(110f, 70f, Mathf.Clamp01(t * 4f)), t) * Mathf.Exp(-t * 4f) + N() * Mathf.Exp(-t * 30f) * 0.3f;

	static float Bajo(float t, float f) => (Triangulo(t * f) * 0.8f + Cuadrada(t * f, 0.5f) * 0.15f) * Mathf.Min(1f, t * 300f);
	static float Acordeon(float t, float f) {
		float vib = 1f + Mathf.Sin(t * 34f) * 0.004f;
		return (Cuadrada(t * f * vib, 0.25f) * 0.5f + Cuadrada(t * f * 1.006f, 0.5f) * 0.3f) * Mathf.Min(1f, t * 80f);
	}
	static float Pulso(float t, float f) => Cuadrada(t * f, 0.25f) * Mathf.Min(1f, t * 300f) * (0.45f + 0.55f * Mathf.Exp(-t * 5f));
	static float Punteo(float t, float f) => (Triangulo(t * f) * 0.6f + Cuadrada(t * f, 0.125f) * 0.25f) * Mathf.Exp(-t * 5f) * Mathf.Min(1f, t * 400f);
	static float Colchon(float t, float f) => (Diente(t * f) + Diente(t * f * 1.006f)) * 0.25f * Mathf.Min(1f, t * 3f);
	static float Campana(float t, float f) => (Seno(f, t) + Seno(f * 2.76f, t) * 0.25f) * Mathf.Exp(-t * 3f);
	static float Metales(float t, float f) {
		float vib = 1f + Mathf.Sin(t * 30f) * 0.004f * Mathf.Min(1f, t * 3f);
		return (Diente(t * f * vib) * 0.5f + Diente(t * f * 1.004f) * 0.4f) * Mathf.Min(1f, t * 25f);
	}

	static float[] Suavizar(float[] d, float corte) {
		var pb = new PasoBajo(corte);
		var r = new float[d.Length];
		for (int i = 0; i < d.Length; i++) r[i] = pb[d[i]];
		return r;
	}

	enum Ritmo { Merengue, Electro, Calma, Marcha, Rapido, Lento }

	//Compone una pieza: acordes (raíz MIDI por compás y si es menor), un ritmo y una melodía generada a partir de un motivo
	static float[] Componer(int semilla, float bpm, int[] raices, bool[] menores, Ritmo ritmo, Func<float, float, float> lead, float volLead, int repetir = 2) {
		int compases = raices.Length * repetir;
		var p = new Pista(bpm, compases);
		var r = new System.Random(semilla);
		//motivo rítmico de 2 compases (posiciones en corcheas)
		var motivo = new System.Collections.Generic.List<(int pos, int largo, int grado)>();
		int pos = 0;
		while (pos < 16) {
			int largo = ritmo == Ritmo.Lento || ritmo == Ritmo.Calma ? 2 + r.Next(3) : 1 + r.Next(3);
			if (pos + largo > 16) largo = 16 - pos;
			int grado = r.Next(5);
			if (r.NextDouble() < 0.18 && pos > 0) { pos += largo; continue; }
			motivo.Add((pos, largo, grado));
			pos += largo;
		}
		for (int c = 0; c < compases; c++) {
			int ia = c % raices.Length;
			int raiz = raices[ia];
			bool menor = menores[ia];
			int tercera = menor ? 3 : 4;
			float b = c * 4;
			int[] acorde = { 0, tercera, 7, 12, 12 + tercera };
			//colchón armónico
			float vc = ritmo == Ritmo.Calma || ritmo == Ritmo.Lento ? 0.09f : 0.05f;
			p.Nota(b, 4f, Colchon, vc, raiz + 12);
			p.Nota(b, 4f, Colchon, vc * 0.8f, raiz + 12 + tercera);
			p.Nota(b, 4f, Colchon, vc * 0.7f, raiz + 19);
			switch (ritmo) {
				case Ritmo.Merengue:
					for (int k = 0; k < 4; k++) {
						p.Golpe(b + k, k % 2 == 0 ? (Func<float, float>)Parche : Tambora, k % 2 == 0 ? 0.25f : 0.55f, 0.3f);
						p.Golpe(b + k + 0.75f, Tambora, 0.3f, 0.25f);
					}
					for (int k = 0; k < 16; k++) p.Golpe(b + k * 0.25f, Guira, k % 4 == 0 ? 0.3f : k % 2 == 0 ? 0.18f : 0.12f, 0.08f);
					for (int k = 0; k < 4; k++) {
						p.Nota(b + k, 0.45f, Bajo, 0.34f, raiz - 12 + (k % 2 == 1 ? 7 : 0));
						p.Nota(b + k + 0.5f, 0.4f, Bajo, 0.22f, raiz - 12 + (k % 2 == 1 ? 7 : 12));
					}
					for (int k = 0; k < 8; k++) if (k % 2 == 1) p.Nota(b + k * 0.5f, 0.3f, Punteo, 0.1f, raiz + 12 + acorde[(k / 2) % 3]);
					break;
				case Ritmo.Electro:
					for (int k = 0; k < 4; k++) p.Golpe(b + k, Bombo, 0.7f, 0.35f);
					p.Golpe(b + 1, Caja, 0.35f, 0.25f);
					p.Golpe(b + 3, Caja, 0.35f, 0.25f);
					for (int k = 0; k < 8; k++) p.Golpe(b + k * 0.5f, Platillo, k % 2 == 1 ? 0.25f : 0.1f, 0.08f);
					for (int k = 0; k < 8; k++) p.Nota(b + k * 0.5f, 0.4f, Bajo, 0.3f, raiz - 12 + (k % 2 == 1 ? 12 : 0));
					for (int k = 0; k < 16; k++) p.Nota(b + k * 0.25f, 0.2f, Pulso, 0.05f, raiz + 24 + acorde[k % 4]);
					break;
				case Ritmo.Calma:
					p.Golpe(b, Bombo, 0.4f, 0.4f);
					p.Golpe(b + 2.5f, Bombo, 0.25f, 0.4f);
					p.Golpe(b + 2, Parche, 0.15f, 0.2f);
					for (int k = 0; k < 8; k++) p.Nota(b + k * 0.5f, 0.6f, Campana, 0.07f, raiz + 24 + acorde[(k * 2) % 5]);
					p.Nota(b, 1.8f, Bajo, 0.28f, raiz - 12);
					p.Nota(b + 2, 1.8f, Bajo, 0.24f, raiz - 5);
					break;
				case Ritmo.Marcha:
					p.Golpe(b, Timbal, 0.55f, 1f);
					p.Golpe(b + 2, Timbal, 0.4f, 1f);
					for (int k = 0; k < 8; k++) p.Golpe(b + k * 0.5f, Caja, k % 4 == 3 ? 0.25f : 0.1f, 0.25f);
					if (c % 2 == 1) for (int k = 0; k < 4; k++) p.Golpe(b + 3 + k * 0.25f, Caja, 0.12f + k * 0.04f, 0.2f);
					p.Nota(b, 1.6f, Bajo, 0.3f, raiz - 12);
					p.Nota(b + 2, 1.6f, Bajo, 0.28f, raiz - 12 + 7);
					p.Nota(b, 4f, Metales, 0.05f, raiz + 12 + tercera);
					break;
				case Ritmo.Rapido:
					for (int k = 0; k < 8; k++) if (k % 2 == 0 || k == 7) p.Golpe(b + k * 0.5f, Bombo, 0.75f, 0.35f);
					p.Golpe(b + 1, Caja, 0.45f, 0.25f);
					p.Golpe(b + 3, Caja, 0.45f, 0.25f);
					for (int k = 0; k < 16; k++) p.Golpe(b + k * 0.25f, Platillo, k % 4 == 2 ? 0.2f : 0.07f, 0.06f);
					for (int k = 0; k < 16; k++) p.Nota(b + k * 0.25f, 0.2f, Bajo, 0.28f, raiz - 12 + (k % 8 == 6 ? 12 : k % 8 == 7 ? 7 : 0));
					p.Nota(b, 2f, Metales, 0.07f, raiz + 12);
					p.Nota(b + 2.5f, 1.5f, Metales, 0.06f, raiz + 12 + tercera);
					break;
				case Ritmo.Lento:
					p.Golpe(b, Timbal, 0.3f, 1.5f);
					p.Nota(b, 4f, Bajo, 0.22f, raiz - 12);
					break;
			}
			//melodía: el motivo sobre las notas del acorde; la segunda mitad de cada frase varía
			bool segunda = (c / 2) % 2 == 1;
			int offset = (c % 2) * 8;
			foreach (var (mp, ml, mg) in motivo) {
				if (mp < offset || mp >= offset + 8) continue;
				int g = mg;
				if (segunda && mp >= 8) g = (g + 2) % 5;
				int nota = raiz + 12 + acorde[g];
				if (nota < 60) nota += 12;
				if (nota > 84) nota -= 12;
				p.Nota(b + (mp - offset) * 0.5f, ml * 0.5f * 0.92f, lead, volLead, nota);
			}
		}
		return p.d;
	}

	static bool[] Menores(params int[] m) => m.Select(x => x == 1).ToArray();

	static void CrearMusica(Sonido s) {
		//Menú y graduación: merengue en sol mayor
		s.mMenu = GuardarClip("MusicaMenu", Suavizar(Componer(11, 132f, new[] { 43, 48, 50, 43, 43, 48, 50, 55 }, Menores(0, 0, 0, 0, 0, 0, 0, 0), Ritmo.Merengue, Acordeon, 0.16f), 6000f), true, 0.75f);
		s.mGraduacion = GuardarClip("MusicaGraduacion", Suavizar(Componer(23, 138f, new[] { 48, 53, 55, 48, 45, 53, 55, 48 }, Menores(0, 0, 0, 0, 1, 0, 0, 0), Ritmo.Merengue, Metales, 0.14f), 6000f), true, 0.75f);
		//Sala de mejoras: tranquila, tipo bachata lenta en la menor
		s.mMejoras = GuardarClip("MusicaMejoras", Suavizar(Componer(31, 104f, new[] { 45, 41, 48, 43 }, Menores(1, 0, 0, 0), Ritmo.Calma, Punteo, 0.2f, 3), 5000f), true, 0.75f);
		//Zonas
		s.mZonas = new AudioClip[5];
		s.mZonas[(int)ZonaId.Programacion] = GuardarClip("MusicaProgramacion", Suavizar(Componer(41, 122f, new[] { 45, 45, 41, 43, 45, 45, 40, 40 }, Menores(1, 1, 0, 0, 1, 1, 0, 0), Ritmo.Electro, Pulso, 0.1f), 6000f), true, 0.75f);
		s.mZonas[(int)ZonaId.Biblioteca] = GuardarClip("MusicaBiblioteca", Suavizar(Componer(53, 98f, new[] { 50, 46, 48, 45 }, Menores(1, 0, 0, 1), Ritmo.Calma, Campana, 0.18f, 4), 5000f), true, 0.75f);
		s.mZonas[(int)ZonaId.Redes] = GuardarClip("MusicaRedes", Suavizar(Componer(67, 132f, new[] { 40, 40, 36, 38, 40, 43, 38, 35 }, Menores(1, 1, 0, 0, 1, 0, 0, 0), Ritmo.Electro, Pulso, 0.1f), 6500f), true, 0.75f);
		s.mZonas[(int)ZonaId.Computos] = GuardarClip("MusicaComputos", Suavizar(Componer(79, 126f, new[] { 43, 43, 39, 41, 43, 46, 41, 38 }, Menores(1, 1, 0, 0, 1, 0, 0, 0), Ritmo.Rapido, Pulso, 0.09f), 6000f), true, 0.75f);
		s.mZonas[(int)ZonaId.Auditorio] = GuardarClip("MusicaAuditorio", Suavizar(Componer(83, 104f, new[] { 48, 44, 46, 43, 48, 44, 41, 43 }, Menores(1, 0, 0, 0, 1, 0, 1, 0), Ritmo.Marcha, Metales, 0.12f), 5500f), true, 0.75f);
		//Jefes
		s.mJefe = GuardarClip("MusicaJefe", Suavizar(Componer(97, 142f, new[] { 36, 36, 32, 34, 36, 39, 34, 35 }, Menores(1, 1, 0, 0, 1, 0, 0, 0), Ritmo.Rapido, Metales, 0.1f), 6500f), true, 0.8f);
		s.mFinal = GuardarClip("MusicaDefensaFinal", Suavizar(Componer(101, 136f, new[] { 38, 34, 36, 33, 38, 41, 36, 37 }, Menores(1, 0, 0, 1, 1, 0, 0, 0), Ritmo.Rapido, Acordeon, 0.11f), 6500f), true, 0.8f);
		//Derrota
		s.mDerrota = GuardarClip("MusicaDerrota", Suavizar(Componer(113, 70f, new[] { 50, 46, 43, 45 }, Menores(1, 0, 1, 0), Ritmo.Lento, Metales, 0.12f, 1), 3500f), true, 0.75f);
	}

	static void CrearSonidoPrefab() {
		var go = new GameObject("Sonido");
		var s = go.AddComponent<Sonido>();
		CrearEfectos(s);
		CrearMusica(s);
		Directory.CreateDirectory("Assets/Resources");
		PrefabUtility.SaveAsPrefabAsset(go, "Assets/Resources/Sonido.prefab");
		UnityEngine.Object.DestroyImmediate(go);
	}
}
