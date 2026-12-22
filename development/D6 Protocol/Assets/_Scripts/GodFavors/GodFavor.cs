public class GodFavor
{
    public GodFavorSO Data { get; }
    public string Name => Data.Name;
    public FavorOption SelectedOption;
    public Player Owner { get; }
    public bool IsCancelled;

    public GodFavor(GodFavorSO data, Player owner)
    {
        Data = data;
        Owner = owner;
    }
}