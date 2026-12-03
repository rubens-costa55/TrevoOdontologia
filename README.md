<p align="center">
  <img src="TrevoOdontologia/TrevoOdontologia/Assets/TrevoLogo.jpeg" alt="Trevo Odontologia" width="260">
</p>

<h1 align="center">Trevo Odontologia</h1>

<p align="center">
  Sistema de gestão para clínicas odontológicas: agenda, prontuário, odontograma,<br>
  orçamentos, financeiro, estoque e comunicação com o paciente pelo WhatsApp.
</p>

<p align="center">
  <img src="https://img.shields.io/badge/C%23-.NET%208-512BD4?logo=dotnet&logoColor=white" alt=".NET 8">
  <img src="https://img.shields.io/badge/Windows%20Forms-desktop-0078D4?logo=windows&logoColor=white" alt="Windows Forms">
  <img src="https://img.shields.io/badge/SQLite-banco%20local-003B57?logo=sqlite&logoColor=white" alt="SQLite">
  <img src="https://img.shields.io/badge/vers%C3%A3o-1.0.1-2E7D5B" alt="Versão 1.0.1">
</p>

> [!NOTE]
> As imagens deste README usam **dados fictícios de demonstração**: nenhum paciente mostrado é real.

---

## ✨ Funcionalidades

- 📊 **Dashboard** — consultas do dia, próximo paciente, indicadores, calendário e lembretes (aniversariantes, retornos e estoque baixo)
- 📅 **Agenda** — visão por dia, semana ou lista; arrastar para remarcar; conflitos de dentista, cadeira e paciente; horário de atendimento de cada profissional; bloqueio de horários (opcional) e **encaixe de última hora**
- 👥 **Pacientes** — cadastro com validação de CPF, telefone e e-mail; busca rápida com **Ctrl+F** em qualquer tela
- 📋 **Prontuário** — resumo, anamnese, evoluções clínicas e documentos anexados
- 🦷 **Odontograma** — dentes permanentes e de leite, situação de cada dente com cores
- 🩺 **Tratamentos** — plano de tratamento ligado ao financeiro
- 🧾 **Orçamentos** — desconto, entrada e parcelamento; aprovação gera as cobranças automaticamente
- 📄 **Documentos em PDF** — orçamento, receita, atestado e recibo (com valor por extenso), com o logo da clínica
- 💰 **Financeiro** — receitas, despesas, contas a receber e em atraso, gráficos e formas de pagamento
- 📦 **Estoque** — materiais, entradas, saídas, histórico e alerta de estoque mínimo
- 💬 **Comunicação** — modelos de mensagem e envio pelo WhatsApp (confirmação, lembrete, aniversário...)
- 📈 **Relatórios** — consultas, financeiro, tratamentos, pacientes e profissionais, com exportação para Excel (CSV)
- ⚙️ **Configurações** — usuários, perfis de acesso por módulo, procedimentos e valores, dados da clínica e backup
- 💾 **Backup automático diário** com restauração, e sugestão de guardar a cópia na nuvem
- 🔒 **Segurança** — senhas com hash PBKDF2, troca de senha obrigatória no primeiro acesso e permissões por perfil

## 🛠️ Tecnologias

| | |
|---|---|
| Linguagem | C# / .NET 8 (Windows Forms) |
| Banco de dados | SQLite (`Microsoft.Data.Sqlite`) |
| PDFs | QuestPDF |
| Gráficos | ScottPlot |

## ▶️ Como executar

```powershell
git clone https://github.com/rubens-costa55/TrevoOdontologia.git
cd TrevoOdontologia\TrevoOdontologia
dotnet run --project TrevoOdontologia
```

Primeiro acesso: usuário **admin**, senha **admin123** (o sistema pede para criar uma senha nova).

## 📦 Gerar o pacote de instalação

```powershell
powershell -ExecutionPolicy Bypass -File TrevoOdontologia\Instalacao\GerarPacote.ps1
```

Gera `Entrega\Trevo Odontologia <versão>.zip` com o programa completo (não precisa instalar o .NET), o `INSTALAR.bat`, que cria os atalhos, e o `LEIA-ME.txt`. Os dados da clínica ficam fora da pasta do programa, então atualizar é só rodar o instalador de novo.

---

## 📸 Telas do sistema

> [!IMPORTANT]
> **Todos os dados que aparecem nas imagens são fictícios.**
> Os nomes de pacientes, CPFs, telefones, e-mails, endereços, profissionais, consultas, valores e
> informações de saúde foram inventados só para demonstrar o sistema. Eles não pertencem a nenhuma
> pessoa real e não vêm de nenhuma clínica. Qualquer semelhança com pessoas reais é mera coincidência.

### ⏳ Tela de carregamento
![Tela de carregamento](docs/telas/01-carregamento.png)

### 🔐 Login
![Login](docs/telas/02-login.png)

### 📊 Dashboard
![Dashboard](docs/telas/03-dashboard.png)

### 👥 Pacientes
![Pacientes](docs/telas/04-pacientes.png)

### 📋 Prontuário — Resumo
![Prontuário - Resumo](docs/telas/05-prontuario-resumo.png)

### 📝 Prontuário — Anamnese
![Prontuário - Anamnese](docs/telas/06-prontuario-anamnese.png)

### 🦷 Odontograma
![Odontograma](docs/telas/07-odontograma.png)

### 🩺 Tratamentos
![Tratamentos](docs/telas/08-tratamentos.png)

### 🧾 Orçamentos
![Orçamentos](docs/telas/09-orcamentos.png)

### 💳 Financeiro do paciente
![Financeiro do paciente](docs/telas/10-financeiro-paciente.png)

### 📅 Agenda — Semana
![Agenda - Semana](docs/telas/11-agenda-semana.png)

### 📆 Agenda — Dia
![Agenda - Dia](docs/telas/12-agenda-dia.png)

### 👩‍⚕️ Profissionais
![Profissionais](docs/telas/13-profissionais.png)

### 💰 Financeiro
![Financeiro](docs/telas/14-financeiro.png)

### 📦 Estoque
![Estoque](docs/telas/15-estoque.png)

### 💬 Comunicação
![Comunicação](docs/telas/16-comunicacao.png)

### 📈 Relatórios
![Relatórios](docs/telas/17-relatorios.png)

### ⚙️ Configurações
![Configurações](docs/telas/18-configuracoes.png)

---

<p align="center">Desenvolvido por <a href="https://github.com/rubens-costa55">@rubens-costa55</a></p>
