using DoggoToss.Core;
using DoggoToss.Data;
using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>Scene entry point: builds a new run from the balance config and binds the Prepare screen.</summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        [SerializeField] BalanceConfigSO config;
        [SerializeField] PrepareScreen screen;

        public BalanceDef Balance { get; private set; }
        public RunState Run { get; private set; }
        public InventoryService Service { get; private set; }

        void Awake() => NewRun();

        public void NewRun()
        {
            Balance ??= config.ToDef();
            Run = RunFactory.NewRun(Balance);
            Service = new InventoryService(Run);
            screen.Bind(Service, Run);
        }
    }
}
