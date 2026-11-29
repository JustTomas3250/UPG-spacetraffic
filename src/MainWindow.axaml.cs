using Avalonia.Controls;
using Avalonia.Input;
using System;

namespace SpaceTraffic
{
    public partial class MainWindow : Window
    {
        /// <summary>
        /// Initializes new MainWindow without any specified scenario
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();

            //základní pozicování grafu, aby se to nemuselo dělat každý animační tick
            chart.IsVisible = false;
            chart.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right;
            chart.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top;

            //načtení grafu
            MainViewControl.LoadChart(chart);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            MainViewControl.KeyPressed(e);
        }

        /// <summary>
        /// Initializes new MainWindow with specified scenario
        /// </summary>
        /// <param name="scenario">name of the scenario</param>
        public MainWindow(string scenario) : this()
        {
            MainViewControl.LoadData(scenario);
        }
    }
}