namespace BusinessMixerUI;

public class Participant(int id, string firstName, string lastName, string company = "", string position = "")
{
    public int Id { get; set; } = id;
    public string FirstName { get; set; } = firstName;
    public string LastName { get; set; } = lastName;
    public string Company { get; set; } = company;
    public string Position { get; set; } = position;
}