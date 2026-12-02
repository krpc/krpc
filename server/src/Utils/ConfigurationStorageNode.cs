namespace KRPC.Utils
{
    abstract class ConfigurationStorageNode : IPersistenceLoad, IPersistenceSave
    {
        /// <summary>
        /// Copy the settings into the persistent fields, before a save.
        /// </summary>
        protected virtual void BeforeSave ()
        {
        }

        /// <summary>
        /// Copy the persistent fields into the settings, after a load.
        /// </summary>
        protected virtual void AfterLoad ()
        {
        }

        void IPersistenceLoad.PersistenceLoad ()
        {
            AfterLoad ();
        }

        void IPersistenceSave.PersistenceSave ()
        {
            BeforeSave ();
        }
    }
}
