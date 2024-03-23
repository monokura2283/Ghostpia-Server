namespace dev.Interface
{
    public interface IToServerEntity<out TServerEntity>
    {
        TServerEntity ToServerEntity();    
    }
}