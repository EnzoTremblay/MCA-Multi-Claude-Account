<div align="center">
  <img src="wwwroot/logo.png" width="96" alt="MCA logo">
  <h1>MultiClaudeAccount (MCA)</h1>
  <p><b>Gère et lance plusieurs comptes Claude Desktop sur un même PC Windows.</b></p>
  <p>🌐 <a href="README.md">English</a> · <b>Français</b></p>
</div>

---

MCA est une petite application de bureau (Windows 11) qui te laisse créer, lancer et
organiser autant de comptes Claude Desktop que tu veux — chacun avec sa **propre session
isolée**. Tu restes connecté à plusieurs comptes en parallèle et tu passes de l'un à l'autre
en un clic.

- 🔍 Recherche instantanée dans la liste des comptes
- ➕ Ajout d'un compte en un clic (crée le script + ouvre la connexion)
- 🗂️ Ouvrir le dossier · éditer le script · renommer · déplacer · archiver · supprimer
- 🌗 Thème clair/sombre automatique · 🌐 interface bilingue (FR/EN) · ⓘ page d'aide intégrée
- 🪶 Léger : .NET + WebView2 (pas de Chromium embarqué)

## Installation

### La façon la plus simple — via Claude Code

Colle cette commande dans **Claude Code** (ou dans un terminal **PowerShell**) :

```powershell
$d="$env:USERPROFILE\MCA-src"; if(Test-Path $d){git -C $d pull} else {git clone https://github.com/EnzoTremblay/MCA-Multi-Claude-Account.git $d}; & "$d\install.ps1"
```

C'est tout. L'app se compile, un raccourci **MultiClaudeAccount** apparaît sur ton Bureau,
et MCA se lance.

> **Prérequis** : Windows 11, **Claude Desktop** installé, et le **SDK .NET 10**.
> Si le SDK manque, installe-le d'abord :
> ```powershell
> winget install Microsoft.DotNet.SDK.10
> ```

### Installation manuelle

```powershell
git clone https://github.com/EnzoTremblay/MCA-Multi-Claude-Account.git
cd MCA-Multi-Claude-Account
./install.ps1
```

## Utilisation

1. Lance **MultiClaudeAccount** depuis le raccourci du Bureau.
2. Clique **+ Ajouter**, donne un nom au compte, puis connecte-toi dans la fenêtre Claude
   qui s'ouvre.
3. Ensuite, un clic sur un compte relance sa session.

Ouvre le bouton **ⓘ** dans l'app pour le guide pas-à-pas. Deux points importants y sont
rappelés :

- **Ferme les fenêtres Claude** qui restent ouvertes dans la barre des tâches avant
  d'ajouter un nouveau compte.
- Pour une première connexion, utilise ton **adresse courriel** plutôt que Google, pour que
  le nouveau compte se connecte proprement et séparément.

Change la langue de l'interface à tout moment avec le bouton **EN / FR** en haut à droite.

## Comment ça marche

Chaque compte = un dossier contenant un script `.vbs` qui lance
`Claude.exe --user-data-dir=...` vers un profil dédié. La liste des comptes est stockée dans
`%USERPROFILE%\Claude-Accounts\accounts.json`. MCA n'embarque pas de navigateur : il utilise
le runtime **WebView2** déjà présent sur Windows 11.

## Licence

[MIT](LICENSE)
