using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MathGame
{
    [QueryProperty(nameof(Dificuldade), "dificuldade")]
    [QueryProperty(nameof(Ops), "ops")]
    public partial class GamePage : ContentPage
    {
        const int TimePerQuestion = 30;
        const int MaxQuestions = 10;

        int secondsRemaining;
        System.Timers.Timer questionTimer;

        int currentQuestion = 0;

        int iLB1 = 0;
        int iLB2 = 0;
        int iLB3 = 0;

        float fR = 0.0f;
        int iAcertouCount = 0;
        int iErrouCount = 0;

        int iDificuldade = 0; // 0=fácil,1=médio,2=difícil

        // adicional estático por dificuldade: fácil=0, médio=5, difícil=10
        readonly int[] DifficultyExtra = { 0, 5, 10 };

        int totalPoints = 0;

        Random rand = new Random();

        int opsMask = 15; // padrão: todas as operações (bits 0..3)

        // flags para garantir que aguardamos os dois parâmetros da query
        bool opsSetFromQuery = false;
        bool difSetFromQuery = false;

        public GamePage()
        {
            InitializeComponent();
            // NÃO chamar GerarJogo() aqui — aguardaremos os QueryProperties
            currentQuestion = 0;
            btOK.IsEnabled = false;
            txR.IsEnabled = false;
        }

        // propriedade usada pelo Shell para receber dificuldade
        public string Dificuldade
        {
            set
            {
                if (int.TryParse(value, out var v))
                {
                    iDificuldade = Math.Clamp(v, 0, 2);
                    difSetFromQuery = true;
                    TryStartAfterQuery();
                }
            }
        }

        // propriedade para receber ops via Shell query
        public string Ops
        {
            set
            {
                if (int.TryParse(value, out var v))
                {
                    opsMask = v;
                    opsSetFromQuery = true;
                    TryStartAfterQuery();
                }
            }
        }

        // Inicia/reseta o jogo apenas quando ambos os parâmetros foram recebidos
        void TryStartAfterQuery()
        {
            // se ambos vieram pela query, ou ao menos a dificuldade veio (compatibilidade)
            if (difSetFromQuery && opsSetFromQuery)
            {
                ResetGame();
            }
            else if (difSetFromQuery && !opsSetFromQuery)
            {
                // aceitamos também iniciar só com dificuldade definida (ops usa valor padrão)
                ResetGame();
            }
            // caso contrário aguardamos
        }

        private async void btOK_Clicked(object sender, EventArgs e)
        {
            if (currentQuestion == 0 || currentQuestion > MaxQuestions) return;

            // desabilita imediatamente para evitar múltiplos cliques até a próxima pergunta
            btOK.IsEnabled = false;
            txR.IsEnabled = false;

            StopTimer();

            float fResult = 0.0f;
            try
            {
                fResult = Convert.ToSingle(txR.Text);
            }
            catch (Exception)
            {
                await DisplayAlertAsync("ERRO", "Digite um número válido!", "OK");
                // reinicia o cronômetro e reabilita entrada enquanto a mesma pergunta ainda está ativa
                StartTimer();
                btOK.IsEnabled = true;
                txR.IsEnabled = true;
                return;
            }

            if (Math.Abs(fResult - fR) < 0.0001f)
            {
                iAcertouCount++;
                lbAcertou.Text = $"Acertos: {iAcertouCount}";
                imR.Source = "win.png";

                int extraDifficulty = DifficultyExtra[Math.Clamp(iDificuldade, 0, DifficultyExtra.Length - 1)];
                int secondsBonus = Math.Max(0, secondsRemaining);
                int gained = extraDifficulty + secondsBonus;

                totalPoints += gained;
                lbScore.Text = $"Pontos: {totalPoints}";
                lbLastGain.Text = $"+{gained}";

                _ = ClearLastGainAsync();
            }
            else
            {
                iErrouCount++;
                lbErrou.Text = $"Erros: {iErrouCount}";
                imR.Source = "loose.png";
            }

            await Task.Delay(1500);

            // se já respondeu a última pergunta, encerra
            if (currentQuestion >= MaxQuestions)
            {
                EndGame();
                return;
            }

            imR.Source = "question.png";
            GerarJogo(); // aqui o botão será reabilitado
        }

        async Task ClearLastGainAsync()
        {
            await Task.Delay(1500);
            lbLastGain.Text = "";
        }

        void StartTimer()
        {
            StopTimer();

            secondsRemaining = TimePerQuestion;
            UpdateTimerUi();

            questionTimer = new System.Timers.Timer(1000);
            questionTimer.Elapsed += (s, e) =>
            {
                Dispatcher.Dispatch(async () =>
                {
                    secondsRemaining--;
                    UpdateTimerUi();

                    if (secondsRemaining <= 0)
                    {
                        StopTimer();

                        // desabilita botão/entrada ao expirar o tempo
                        btOK.IsEnabled = false;
                        txR.IsEnabled = false;

                        // timeout: conta como erro (sem pontos)
                        iErrouCount++;
                        lbErrou.Text = $"Erros: {iErrouCount}";
                        imR.Source = "loose.png";

                        await Task.Delay(1500);

                        // se era a última pergunta, encerra
                        if (currentQuestion >= MaxQuestions)
                        {
                            EndGame();
                            return;
                        }

                        imR.Source = "question.png";
                        GerarJogo(); // reabilita botão
                    }
                });
            };
            questionTimer.Start();
        }

        void StopTimer()
        {
            if (questionTimer != null)
            {
                questionTimer.Stop();
                questionTimer.Dispose();
                questionTimer = null;
            }
        }

        void UpdateTimerUi()
        {
            pbTimer.Progress = Math.Max(0, secondsRemaining / (double)TimePerQuestion);
            lbTimer.Text = $"{secondsRemaining}s";
            // atualizar indicador de pergunta
            if (MaxQuestions > 0)
            {
                pbQuestions.Progress = Math.Min(1.0, currentQuestion / (double)MaxQuestions);
                lbQuestion.Text = $"Pergunta {currentQuestion}/{MaxQuestions}";
            }
        }

        public void GerarJogo()
        {
            // incrementa e verifica limite
            currentQuestion++;
            if (currentQuestion > MaxQuestions)
            {
                EndGame();
                return;
            }

            // Gera lista de operações permitidas a partir do opsMask
            var allowed = new List<int>();
            if ((opsMask & 1) != 0) allowed.Add(1); // adição
            if ((opsMask & 2) != 0) allowed.Add(2); // subtração
            if ((opsMask & 4) != 0) allowed.Add(3); // multiplicação
            if ((opsMask & 8) != 0) allowed.Add(4); // divisão

            // se nenhuma operação selecionada, usa adição por padrão
            if (allowed.Count == 0)
            {
                allowed.Add(1);
            }

            // ajuste conforme mapeamento 0=Fácil,1=Médio,2=Difícil
            if (iDificuldade == 0)
            {
                iLB1 = rand.Next(1, 10);
                iLB3 = rand.Next(1, 10);
            }
            else if (iDificuldade == 1)
            {
                iLB1 = rand.Next(10, 50);
                iLB3 = rand.Next(10, 50);
            }
            else // iDificuldade == 2
            {
                iLB1 = rand.Next(50, 100);
                iLB3 = rand.Next(50, 100);
            }

            // seleciona operação aleatória dentre as permitidas
            iLB2 = allowed[rand.Next(allowed.Count)];

            lb1.Text = Convert.ToString(iLB1);
            lb3.Text = Convert.ToString(iLB3);

            switch (iLB2)
            {
                case 1:
                    fR = (iLB1 + iLB3);
                    lb2.Text = "+";
                    break;

                case 2:
                    fR = (iLB1 - iLB3);
                    lb2.Text = "-";
                    break;

                case 3:
                    fR = (iLB1 * iLB3);
                    lb2.Text = "*";
                    break;

                case 4:
                    fR = (Convert.ToSingle(iLB1) / Convert.ToSingle(iLB3));
                    lb2.Text = "÷";
                    break;
            }

            txR.Text = "";
            btOK.IsEnabled = true;
            txR.IsEnabled = true;
            UpdateTimerUi();
            StartTimer();
        }

        void EndGame()
        {
            StopTimer();
            btOK.IsEnabled = false;
            txR.IsEnabled = false;
            lbQuestion.Text = $"Partida encerrada ({currentQuestion}/{MaxQuestions})";
            pbQuestions.Progress = 1;
            btRestart.IsVisible = true;

            // mostrar resumo rápido
            _ = Dispatcher.DispatchAsync(async () =>
            {
                await DisplayAlert("Fim de partida", $"Pontos: {totalPoints}\nAcertos: {iAcertouCount}\nErros: {iErrouCount}", "OK");
            });
        }

        void ResetGame()
        {
            StopTimer();
            currentQuestion = 0;
            totalPoints = 0;
            iAcertouCount = 0;
            iErrouCount = 0;
            lbScore.Text = $"Pontos: {totalPoints}";
            lbAcertou.Text = $"Acertos: {iAcertouCount}";
            lbErrou.Text = $"Erros: {iErrouCount}";
            lbLastGain.Text = "";
            btRestart.IsVisible = false;
            btOK.IsEnabled = true;
            txR.IsEnabled = true;
            GerarJogo();
        }

        private void BtRestart_Clicked(object sender, EventArgs e)
        {
            ResetGame();
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            StopTimer();
        }
    }
}