<p align="center">
  <img src="docs/icona.png" width="96" alt="Icona RaccordaDwg">
</p>

<h1 align="center">RaccordaDwg</h1>

<p align="center">
  <b>Raccorda in automatico tutti gli spigoli di un disegno DWG con il raggio che scegli tu.</b><br>
  Un solo file .exe per Windows. Non serve AutoCAD e non serve installare niente.
</p>

<p align="center">
  <a href="https://github.com/PaoloPrandoniTechnology/RaccordaDwg/releases/latest/download/RaccordaDwg.exe"><b>⬇️ Scarica RaccordaDwg.exe</b></a>
</p>

---

## Cosa fa

Apri un disegno, scegli il raggio e il programma sostituisce ogni spigolo vivo tra due rette con un arco tangente di quel raggio. Il risultato viene salvato in un **nuovo** DWG, quindi l'originale non viene mai modificato.

<p align="center">
  <img src="docs/prima-dopo.svg" width="520" alt="Prima: rettangolo con spigoli vivi. Dopo: stesso rettangolo con gli angoli raccordati">
</p>

## Come si usa

<p align="center">
  <img src="docs/finestra.png" alt="Finestra del programma">
</p>

1. Avvia **RaccordaDwg.exe** con un doppio clic.
2. Premi **Sfoglia…** e scegli il disegno `.dwg`.
3. Imposta il **Raggio**, nelle stesse unità del disegno (mm, pollici…).
4. Premi **Raccorda e salva…** e scegli dove salvare. Il nome proposto è `nomefile_raccordato.dwg`.
5. In basso compare quanti vertici sono stati raccordati e quanti sono stati saltati.

La finestra resta aperta, così puoi lavorare più disegni di fila.

> **Primo avvio:** Windows potrebbe mostrare "Windows ha protetto il PC", perché il programma non è firmato digitalmente. Clicca **Ulteriori informazioni → Esegui comunque**.

## Cosa viene raccordato

| Elemento nel disegno | Comportamento |
|---|---|
| **Linee** (`LINE`) che hanno un estremo in comune | Le due linee vengono accorciate e tra loro viene inserito un arco, con lo stesso layer, colore e tipo di linea della prima linea |
| **Polilinee** (`LWPOLYLINE`) | Viene raccordato ogni vertice tra due tratti dritti, compreso il vertice di chiusura se la polilinea è chiusa |

### Cosa viene lasciato com'è

- Vertici dove il raggio non ci sta, perché un segmento è troppo corto.
- Rette allineate, cioè vertici senza un vero angolo.
- Punti dove si incontrano **3 o più** linee.
- Una linea che finisce su una polilinea.
- Tratti ad arco già presenti nelle polilinee.
- Contenuto dei **blocchi**, spline, polilinee 3D.

I vertici saltati vengono contati e mostrati a fine elaborazione.

## Requisiti

- Windows 10 o 11 a 64 bit.
- Nient'altro: l'exe contiene già tutto quello che serve.

## Limiti da conoscere

- Due linee sono considerate unite solo se i loro estremi coincidono fino al **milionesimo** di unità. Linee che si sfiorano senza toccarsi non vengono raccordate.
- Il lavoro avviene sul piano XY. I disegni 3D non sono gestiti.
- I DWG molto vecchi (precedenti ad AutoCAD 2000) potrebbero non essere supportati in scrittura. In quel caso il programma mostra un errore e non salva nulla.
- Controlla sempre il risultato in CAD prima di usarlo in produzione.

## Per sviluppatori

Il progetto è un'applicazione Windows Forms in C# (.NET 10). Per leggere e scrivere i DWG usa la libreria open source [ACadSharp](https://github.com/DomCR/ACadSharp).

```powershell
# compila ed esegue
dotnet run --project RaccordaDwg

# test automatico: crea un disegno di prova, lo raccorda e controlla il risultato
dotnet run --project RaccordaDwg -- --selftest

# crea l'exe unico in RaccordaDwg/publish
dotnet publish RaccordaDwg -c Release -o RaccordaDwg/publish
```

Tutta la logica sta in [`RaccordaDwg/Program.cs`](RaccordaDwg/Program.cs):
- `Fillet.Apply` contiene la geometria dei raccordi;
- `BuildForm` crea la finestra.
