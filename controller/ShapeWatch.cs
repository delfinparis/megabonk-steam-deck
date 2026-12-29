namespace BonkQoLController;

/// <summary>
/// Megabonk can start in a 4:3 picture on a Steam Deck, whatever its settings page says. For a while after the game
/// starts, this puts such a picture back to 1280 x 800. Later changes, and wider shapes such as a TV's, are left alone.
/// </summary>
public sealed class ShapeWatch
{
    public const int Width = 1280, Height = 800;
    const double Every = 2, For = 40;
    const int MaxTries = 4;

    double _start = -1, _next;
    public int Tries { get; private set; }

    /// <summary>True when the size should be set now.</summary>
    public bool Check(double now, int width, int height)
    {
        if (_start < 0) { _start = now; _next = now + Every; }
        if (now < _next || now > _start + For || Tries >= MaxTries) return false;
        _next = now + Every; // leaves time for the last change to show
        if (width <= 0 || height <= 0 || width >= height * 1.5f) return false;
        Tries++;
        return true;
    }
}
