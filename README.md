# Viewer3D

![Viewer3D Icon](icon.png)

**Viewer3D** est une application Windows de visualisation de modèles 3D et de fichiers SVG, pensée pour un usage simple, rapide et local.  
L’application permet de parcourir un dossier, d’afficher les fichiers compatibles, de prévisualiser les modèles et d’ouvrir directement un fichier dans **UltiMaker Cura**.

Le projet est développé en **C# / WPF** avec une interface embarquée via **Microsoft WebView2** et un rendu 3D basé sur **Three.js**.

---

## Sommaire

- [Présentation](#présentation)
- [Fonctionnalités](#fonctionnalités)
- [Formats pris en charge](#formats-pris-en-charge)
- [Technologies utilisées](#technologies-utilisées)
- [Prérequis](#prérequis)
- [Installation](#installation)
- [Utilisation](#utilisation)
- [Paramètres](#paramètres)
- [Structure du projet](#structure-du-projet)
- [Compilation](#compilation)
- [Feuille de route](#feuille-de-route)
- [Contribution](#contribution)
- [Licence](#licence)

---

## Présentation

Viewer3D est une visionneuse locale pour fichiers 3D destinée notamment aux utilisateurs qui manipulent des modèles pour impression 3D.  
Elle permet de sélectionner un dossier, de lister automatiquement les fichiers compatibles et de les afficher dans une interface sombre, claire et directe.

L’objectif est de proposer un outil léger, pratique et intégré à un flux de travail autour de Cura.

---

## Fonctionnalités

- Parcours d’un dossier local contenant des fichiers 3D.
- Liste automatique des fichiers compatibles.
- Navigation dans les sous-dossiers.
- Visualisation interactive des fichiers STL.
- Visualisation des fichiers 3MF.
- Prévisualisation des fichiers SVG.
- Contrôles orbitaux pour manipuler la vue 3D.
- Bouton pour ouvrir le fichier sélectionné dans Cura.
- Paramètre du chemin de l’exécutable Cura.
- Sauvegarde locale des paramètres.
- Option de démarrage avec Windows.
- Option de démarrage réduit dans la zone de notification.
- Option tray pour garder l’application active après fermeture de la fenêtre.

---

## Formats pris en charge

| Format | Description |
|---|---|
| `.stl` | Modèle 3D standard pour impression 3D |
| `.3mf` | Format 3D moderne pour modèles d’impression |
| `.svg` | Image vectorielle affichée dans la visionneuse |

---

## Technologies utilisées

- **C#**
- **WPF**
- **.NET Framework 4.8**
- **Microsoft WebView2**
- **HTML**
- **CSS**
- **JavaScript**
- **Three.js**
- **STLLoader**
- **ThreeMFLoader**
- **OrbitControls**

---

## Prérequis

Avant de lancer ou compiler le projet, il faut disposer de :

- Windows 10 ou Windows 11
- Visual Studio 2022 recommandé
- .NET Framework 4.8 Developer Pack
- Microsoft Edge WebView2 Runtime
- UltiMaker Cura, optionnel mais recommandé pour utiliser l’ouverture directe dans Cura

---

## Installation

### 1. Cloner le dépôt

```bash
git clone https://github.com/OVER-AI-DOMOTIQUE/Viewer3D.git
cd Viewer3D
```

### 2. Ouvrir le projet

Ouvrir le fichier projet dans Visual Studio :

```text
Viewer3D.csproj
```

### 3. Restaurer les dépendances

Visual Studio doit restaurer automatiquement les dépendances nécessaires au projet.

### 4. Compiler

Dans Visual Studio :

```text
Générer > Générer la solution
```

Puis lancer le projet en mode Debug ou Release.

---

## Utilisation

1. Lancez Viewer3D.
2. Cliquez sur **Changer** pour sélectionner un dossier contenant vos fichiers.
3. Sélectionnez un fichier `.stl`, `.3mf` ou `.svg`.
4. Le fichier s’affiche dans la zone principale.
5. Utilisez la souris pour déplacer, tourner ou zoomer sur le modèle 3D.
6. Cliquez sur **Ouvrir dans Cura** pour envoyer le fichier vers Cura.

---

## Paramètres

Viewer3D sauvegarde ses paramètres localement dans le dossier utilisateur Windows.

Paramètres disponibles :

| Paramètre | Rôle |
|---|---|
| Chemin Cura | Chemin de l’exécutable UltiMaker Cura |
| Activer le tray | Garde l’application en arrière-plan après fermeture |
| Démarrer avec Windows | Ajoute Viewer3D au démarrage Windows |
| Démarrer réduit dans le tray | Lance l’application directement réduite |
| Dossier par défaut | Dernier dossier utilisé par l’application |

---

## Structure du projet

```text
Viewer3D/
├── App.xaml
├── App.xaml.cs
├── AssemblyInfo.cs
├── MainWindow.xaml
├── MainWindow.xaml.cs
├── Viewer3D.csproj
├── icon.ico
├── icon.png
└── wwwroot/
    ├── index.html
    ├── style.css
    └── app.js
```

### Rôle des principaux fichiers

| Fichier | Description |
|---|---|
| `MainWindow.xaml.cs` | Logique WPF, communication avec WebView2, lecture des fichiers, paramètres, tray et Cura |
| `wwwroot/index.html` | Structure de l’interface utilisateur |
| `wwwroot/style.css` | Thème sombre et mise en page |
| `wwwroot/app.js` | Rendu Three.js, chargement STL/3MF/SVG et interaction avec C# |
| `Viewer3D.csproj` | Configuration du projet .NET |
| `icon.ico` / `icon.png` | Icônes de l’application |

---

## Compilation

Configuration recommandée :

```text
Configuration : Release
Plateforme : Any CPU ou x64
Framework : .NET Framework 4.8
```

Le projet génère une application Windows exécutable.

---

## Feuille de route

Améliorations possibles pour les prochaines versions :

- Ajout d’un installateur Windows.
- Ajout d’une page de release GitHub.
- Glisser-déposer de fichiers.
- Miniatures des modèles 3D.
- Informations détaillées du modèle : taille, volume, dimensions.
- Support OBJ.
- Support GLB / GLTF.
- Système de favoris.
- Thème personnalisable.
- Meilleure gestion des erreurs WebView2.
- Signature de l’exécutable.
- Publication automatique via GitHub Actions.

---

## Contribution

Les contributions sont les bienvenues.

Pour contribuer :

1. Forker le dépôt.
2. Créer une branche dédiée.
3. Faire les modifications.
4. Tester l’application.
5. Ouvrir une Pull Request.

Exemple :

```bash
git checkout -b feature/ma-fonctionnalite
git commit -m "Ajout de ma fonctionnalité"
git push origin feature/ma-fonctionnalite
```

---

## Licence

Ce projet est distribué sous licence **MIT**.  
Voir le fichier [`LICENSE`](LICENSE) pour plus d’informations.

---

## Auteur

Projet développé par **OVER-AI-DOMOTIQUE**.
