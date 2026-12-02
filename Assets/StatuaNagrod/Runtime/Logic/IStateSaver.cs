namespace StatuaNagrod
{
    // Zapis stanu gracza. Sesja statuy woła go raz po każdej udanej operacji.
    // Zwróć false (i opisz powód w error), gdy zapis się nie udał: sesja przywróci wtedy poprzedni stan
    // i pokaże graczowi komunikat. Wyjątek zgłoszony z TrySave jest traktowany tak samo jak false.
    // Etap E dostarczy prawdziwy zapis do pliku; podłączasz go w jednym miejscu (PlayerStateHolder).
    public interface IStateSaver
    {
        bool TrySave(PlayerState state, out string error);
    }
}
