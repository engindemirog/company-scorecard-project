namespace CompanyScorecard.Identity.Domain;

/// <summary>Kiracı. Kendisi bir organizasyona ait değildir; organizasyona ait varlıkların çapasıdır.</summary>
public sealed class Organization
{
    public Organization(Guid id, string name)
    {
        Id = id;
        Name = name;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; }
}
