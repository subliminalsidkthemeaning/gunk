abstract class Act(string name, int duration, int weight = 10, bool disruptive = false) {
    public readonly string Name = name;
    public readonly int Duration = duration, Weight = weight;
    public readonly bool Disruptive = disruptive;
    public virtual bool Ready(Stage s) => true;
    public virtual void Start(Stage s) { }
    public abstract void Tick(Stage s, int ms);
    public virtual void Cancel(Stage s) => Undo(s);
    public virtual void Undo(Stage s) => s.Reset();

    public static readonly Act[] All = [
        new Notes(), new Prints(), new Crash(), new Peek(), new Judge(), new Friend(),
        new Night(), new Eat(), new Theft(), new Shove(), new Hide(), new Flip()
    ];
}
