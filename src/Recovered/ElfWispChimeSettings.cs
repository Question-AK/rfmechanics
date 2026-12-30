namespace rfmechanics;

public sealed class ElfWispChimeSettings
{
    public double Volume;

    public double VolumeSpring;

    public double VolumeSummer;

    public double VolumeAutumn;

    public double VolumeWinter;

    public int SpringSemitones;

    public int SummerSemitones;

    public int AutumnSemitones;

    public int WinterSemitones;

    public int Notes;

    public int NotesMin;

    public double Range;

    public double Cooldown;

    public double NoteGap;

    public double GapSpread;

    public double VolumeSpread;

    public string[] Sounds = new string[1] { "game:sounds/voice/altoflute" };
}
