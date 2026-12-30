namespace rfmechanics;

public class RaceStartLevelRow
{
    private string race = "";

    private string domain = "";

    public string Race
    {
        get
        {
            return race;
        }
        set
        {
            race = value ?? "";
        }
    }

    public string Domain
    {
        get
        {
            return domain;
        }
        set
        {
            domain = value ?? "";
        }
    }

    public int Level { get; set; }
}
