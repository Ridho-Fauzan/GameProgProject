# Pixel Runner

Game platformer 2D untuk Project Kelompok Game Programming, dibuat dengan Unity 6.

Pemain berlari dari kiri ke kanan, mengumpulkan koin, menghindari atau menginjak slime, lalu menyentuh bendera di ujung level.

## Kriteria Pengumpulan

### 1. Animation
Player punya animasi **Idle, Run, Jump, dan Fall** yang diatur Animator Controller. Animasi berganti otomatis sesuai gerakan player. Slime, koin, dan bendera finish juga punya animasi.

File: `Assets/Animations/`

### 2. World Design
Level disusun dengan **Tilemap**. Isinya tanah, jurang, tanjakan, platform awan, dan dekorasi (pohon, jamur, papan arah). Background-nya punya 2 lapis yang bergerak dengan kecepatan berbeda (parallax).

File: `Assets/Tiles/`, `ParallaxLayer.cs`

### 3. Moving Character
Player bisa jalan ke kiri dan kanan serta melompat. Lompatan lebih tinggi kalau tombol ditahan. Player terpental saat kena musuh dan kembali ke awal kalau jatuh ke jurang. Slime bergerak bolak-balik.

File: `Player.cs`, `Enemy.cs`

### 4. Camera Moving
Kamera mengikuti player dengan gerakan halus dan tidak keluar dari batas level.

File: `CameraFollow.cs`

### 5. Class Inheritance
- `Entity` adalah class induk untuk `Player` dan `Enemy`. Isinya HP, damage, dan arah hadap.
- `Consumable` adalah class induk untuk `Coin`, `HealthPotion`, dan `SpeedBoost`. Isinya deteksi saat diambil dan animasi hilang.

```mermaid
classDiagram
    Entity <|-- Player
    Entity <|-- Enemy
    Consumable <|-- Coin
    Consumable <|-- HealthPotion
    Consumable <|-- SpeedBoost
```

File: `Assets/Scripts/Entities/`, `Assets/Scripts/Consumables/`

### 6. Consumable Object
| Item | Efek |
|---|---|
| Koin | Menambah skor |
| Hati | Menambah 1 HP |
| Permata biru | Lari lebih cepat selama 5 detik |

File: `Assets/Scripts/Consumables/`

## Kontrol

| Tombol | Aksi |
|---|---|
| A / D atau panah kiri / kanan | Jalan |
| Space / W | Lompat |
| R | Restart |

## Kredit
Grafis: [Pixel Platformer](https://kenney.nl/assets/pixel-platformer) oleh Kenney (CC0).
