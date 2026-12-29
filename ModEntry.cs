using System;
using System.Collections.Generic;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace AdiarFestivais
{
    public class DadosSave
    {
        public string? FestivalOriginal { get; set; }
        public string? DataAdiada { get; set; }
    }

    public class ModEntry : Mod
    {
        private DadosSave Dados = new();
        private bool ParticipouHoje = false;
        private bool PerguntouHoje = false;

        public override void Entry(IModHelper helper)
        {
            helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
            helper.Events.GameLoop.DayStarted += OnDayStarted;
            helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
            helper.Events.Display.MenuChanged += OnMenuChanged;
            helper.Events.Content.AssetRequested += OnAssetRequested;
        }

        private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
        {
            Dados = Helper.Data.ReadSaveData<DadosSave>("festival-adiado") ?? new DadosSave();
            AtualizarCache();
        }

        private void OnDayStarted(object? sender, DayStartedEventArgs e)
        {
            ParticipouHoje = false;
            PerguntouHoje = false;

            string hoje = $"{Game1.currentSeason}{Game1.dayOfMonth}";

            if (Dados.DataAdiada != null && Dados.DataAdiada != hoje)
            {
                Dados = new DadosSave();
                Helper.Data.WriteSaveData("festival-adiado", Dados);
                AtualizarCache();
            }
        }

        private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
        {
            if (!Context.IsWorldReady)
                return;

            if (Game1.isFestival())
            {
                ParticipouHoje = true;
            }
        }

        private void OnMenuChanged(object? sender, MenuChangedEventArgs e)
        {
            if (!Context.IsWorldReady || ParticipouHoje || PerguntouHoje)
                return;

            if (e.NewMenu is DialogueBox caixa && Game1.currentLocation?.lastQuestionKey == "Sleep")
            {
                string hoje = $"{Game1.currentSeason}{Game1.dayOfMonth}";
                bool temFestivalOriginal = Utility.isFestivalDay(Game1.dayOfMonth, Game1.season);
                bool temFestivalAdiadoHoje = Dados.DataAdiada == hoje;

                if ((temFestivalOriginal || temFestivalAdiadoHoje) && Game1.dayOfMonth < 28)
                {
                    PerguntouHoje = true;
                    Game1.exitActiveMenu();

                    Response[] opcoes = new Response[]
                    {
                        new Response("AdiarSim", "Sim, adiar para amanhã e dormir"),
                        new Response("AdiarNao", "Não, pular o festival e dormir")
                    };

                    Game1.currentLocation.createQuestionDialogue(
                        "Você ainda não foi ao festival de hoje. Deseja adiá-lo para amanhã?",
                        opcoes,
                        AoResponderPergunta
                    );
                }
            }
        }

        private void AoResponderPergunta(Farmer who, string resposta)
        {
            string hoje = $"{Game1.currentSeason}{Game1.dayOfMonth}";

            if (resposta == "AdiarSim")
            {
                string idOriginal = Dados.FestivalOriginal ?? hoje;
                string amanha = $"{Game1.currentSeason}{Game1.dayOfMonth + 1}";

                Dados = new DadosSave
                {
                    FestivalOriginal = idOriginal,
                    DataAdiada = amanha
                };

                Helper.Data.WriteSaveData("festival-adiado", Dados);
                AtualizarCache();
                Game1.addHUDMessage(new HUDMessage($"Festival adiado para amanhã (dia {Game1.dayOfMonth + 1})!", HUDMessage.newQuest_type));
            }
            else
            {
                Dados = new DadosSave();
                Helper.Data.WriteSaveData("festival-adiado", Dados);
                AtualizarCache();
            }

            Game1.NewDay(0f);
        }

        private void AtualizarCache()
        {
            Helper.GameContent.InvalidateCache("Data/Festivals/FestivalDates");
            if (Dados.DataAdiada != null)
            {
                Helper.GameContent.InvalidateCache($"Data/Festivals/{Dados.DataAdiada}");
            }
        }

        private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
        {
            if (Dados.FestivalOriginal == null || Dados.DataAdiada == null)
                return;

            if (e.NameWithoutLocale.IsEquivalentTo("Data/Festivals/FestivalDates"))
            {
                e.Edit(asset =>
                {
                    var data = asset.AsDictionary<string, string>().Data;
                    if (data.TryGetValue(Dados.FestivalOriginal, out string? nomeFestival))
                    {
                        data[Dados.DataAdiada] = nomeFestival;
                    }
                });
            }

            if (e.NameWithoutLocale.IsEquivalentTo($"Data/Festivals/{Dados.DataAdiada}"))
            {
                e.LoadFrom(
                    () => Helper.GameContent.Load<Dictionary<string, string>>($"Data/Festivals/{Dados.FestivalOriginal}"),
                    AssetLoadPriority.Medium
                );
            }
        }
    }
}
