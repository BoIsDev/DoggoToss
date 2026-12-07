namespace DoggoToss.Core
{
    public enum InvError
    {
        None,
        UnknownItem,
        OutOfBounds,
        Overlap,
        SlotOccupied,
        StashFull,
        NotMergeable,
        MaxLevel,
        TargetNotInBag,
        SameItem,
    }

    public readonly struct InvResult
    {
        public readonly bool Ok;
        public readonly InvError Error;

        InvResult(bool ok, InvError error) { Ok = ok; Error = error; }

        public static InvResult Success => new InvResult(true, InvError.None);
        public static InvResult Fail(InvError error) => new InvResult(false, error);

        public override string ToString() => Ok ? "Ok" : $"Fail({Error})";
    }
}
