using System;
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
        public RunFlow Flow { get; private set; }
        public RunState Run => Flow.Run;
        public InventoryService Service => Flow.Inventory;

        void Awake() => NewRun();

        public void NewRun()
        {
            Balance ??= config.ToDef();
            Flow = new RunFlow(Balance, unchecked((uint)Environment.TickCount));
            screen.Bind(Flow.Inventory, Flow.Run);
            screen.GetComponent<RunScreen>()?.Bind(Flow);
        }
    }
}
