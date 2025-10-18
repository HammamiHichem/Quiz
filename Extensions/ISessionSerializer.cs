namespace Game.Extensions
{
    public interface ISessionSerializer
    {
        void SetObject<T>(ISession session, string key, T value);
        T GetObject<T>(ISession session, string key);
    }
}