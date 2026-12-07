# 07 — Skills de área: impactos reales por uso y por distancia

> Generado por `OpenMU/tests/MUnique.OpenMU.Tests/Balance/PveAreaSkillHarness.cs`.
> **No editar a mano: regenerar** con
> `dotnet test OpenMU/tests/MUnique.OpenMU.Tests --filter FullyQualifiedName~PveAreaSkillHarness`.

A diferencia de [`05-mediciones-offline.md`](05-mediciones-offline.md), que llama a la función de
daño directamente, acá se ejecuta la **acción real** `AreaSkillAttackAction` — la misma que corre
cuando llega el paquete de un cliente — y se cuentan los impactos escuchando el mismo aviso que
recibe el cliente. Por eso esta tabla sí ve el cono de dirección, el acierto que cae con la
distancia y los impactos mínimos y máximos de cada skill.

Condiciones: arma +13, 60 usos por combinación, un solo monstruo de referencia
(**contra un objetivo**: el valor de área con varios monstruos es otra medición).

**Impactos/uso menor que 1** significa que la skill falla: o el objetivo queda fuera del cono, o el
acierto cayó con la distancia. **Mayor que 1** significa que pega varias veces al mismo objetivo.

| Clase | Arquetipo | Skill | Alcance | Distancia | Impactos/uso | Daño/golpe | Daño/uso |
|---|---|---|---|---|---|---|---|
| Blade Master | energia | Twisting Slash | 2 | 1 | 0.98 | 4,321 | 4,249 |
| Blade Master | energia | Rageful Blow | 3 | 1 | 0.93 | 4,653 | 4,343 |
| Blade Master | energia | Rageful Blow | 3 | 3 | 0.93 | 4,945 | 4,616 |
| Blade Master | energia | Strike of Destruction | 5 | 1 | 0.97 | 5,108 | 4,938 |
| Blade Master | energia | Strike of Destruction | 5 | 3 | 0.98 | 5,101 | 5,016 |
| Blade Master | energia | Strike of Destruction | 5 | 5 | 0.92 | 5,106 | 4,680 |
| Blade Master | fuerza | Twisting Slash | 2 | 1 | 0.95 | 3,337 | 3,170 |
| Blade Master | fuerza | Rageful Blow | 3 | 1 | 0.98 | 3,571 | 3,512 |
| Blade Master | fuerza | Rageful Blow | 3 | 3 | 0.93 | 3,554 | 3,318 |
| Blade Master | fuerza | Strike of Destruction | 5 | 1 | 0.97 | 3,706 | 3,582 |
| Blade Master | fuerza | Strike of Destruction | 5 | 3 | 0.97 | 3,710 | 3,586 |
| Blade Master | fuerza | Strike of Destruction | 5 | 5 | 0.95 | 3,734 | 3,547 |
| Dimension Master | energia | Drain Life | 6 | 1 | 0.98 | 1,486 | 1,461 |
| Dimension Master | energia | Drain Life | 6 | 3 | 0.95 | 1,498 | 1,423 |
| Dimension Master | energia | Drain Life | 6 | 5 | 0.93 | 1,408 | 1,315 |
| Dimension Master | energia | Chain Lightning | 6 | 1 | 0.95 | 1,451 | 1,378 |
| Dimension Master | energia | Chain Lightning | 6 | 3 | 0.90 | 1,500 | 1,350 |
| Dimension Master | energia | Chain Lightning | 6 | 5 | 0.95 | 1,507 | 1,431 |
| Dimension Master | energia | Explosion | 6 | 1 | 1.17 | 773 | 902 |
| Dimension Master | energia | Explosion | 6 | 3 | 1.20 | 698 | 837 |
| Dimension Master | energia | Explosion | 6 | 5 | 1.17 | 725 | 846 |
| Dimension Master | energia | Requiem | 6 | 1 | 1.17 | 794 | 927 |
| Dimension Master | energia | Requiem | 6 | 3 | 1.17 | 796 | 929 |
| Dimension Master | energia | Requiem | 6 | 5 | 1.13 | 801 | 907 |
| Dimension Master | energia | Pollution | 6 | 1 | 0.93 | 885 | 826 |
| Dimension Master | energia | Pollution | 6 | 3 | 0.95 | 910 | 864 |
| Dimension Master | energia | Pollution | 6 | 5 | 0.97 | 890 | 860 |
| Dimension Master | energia | Lightning Shock | 6 | 1 | 0.95 | 1,637 | 1,555 |
| Dimension Master | energia | Lightning Shock | 6 | 3 | 0.97 | 1,453 | 1,404 |
| Dimension Master | energia | Lightning Shock | 6 | 5 | 0.90 | 1,680 | 1,512 |
| Duel Master | energia | Flame | 6 | 1 | 0.87 | 2,775 | 2,405 |
| Duel Master | energia | Flame | 6 | 3 | 0.18 | 3,443 | 631 |
| Duel Master | energia | Flame | 6 | 5 | 0.02 | 1,956 | 33 |
| Duel Master | energia | Twister | 6 | 1 | 1.32 | 2,824 | 3,718 |
| Duel Master | energia | Twister | 6 | 3 | 0.73 | 2,806 | 2,058 |
| Duel Master | energia | Twister | 6 | 5 | 0.27 | 2,811 | 750 |
| Duel Master | energia | Evil Spirit | 7 | 1 | 1.15 | 3,145 | 3,617 |
| Duel Master | energia | Evil Spirit | 7 | 3 | 0.77 | 2,806 | 2,152 |
| Duel Master | energia | Evil Spirit | 7 | 5 | 0.42 | 3,014 | 1,256 |
| Duel Master | energia | Evil Spirit | 7 | 7 | 0.07 | 2,958 | 197 |
| Duel Master | energia | Hellfire | 4 | 1 | 0.87 | 3,061 | 2,653 |
| Duel Master | energia | Hellfire | 4 | 3 | 0.97 | 3,270 | 3,161 |
| Duel Master | energia | Aqua Beam | 6 | 1 | 0.92 | 3,002 | 2,752 |
| Duel Master | energia | Aqua Beam | 6 | 3 | 0.97 | 2,992 | 2,893 |
| Duel Master | energia | Aqua Beam | 6 | 5 | 0.93 | 2,955 | 2,758 |
| Duel Master | energia | Cometfall | 3 | 1 | 0.87 | 3,027 | 2,623 |
| Duel Master | energia | Cometfall | 3 | 3 | 0.95 | 3,178 | 3,019 |
| Duel Master | energia | Inferno | 4 | 1 | 0.90 | 3,237 | 2,914 |
| Duel Master | energia | Inferno | 4 | 3 | 0.88 | 3,247 | 2,868 |
| Duel Master | energia | Twisting Slash | 2 | 1 | 0.93 | 1,675 | 1,563 |
| Duel Master | energia | Fire Slash | 2 | 1 | 0.95 | 2,060 | 1,957 |
| Duel Master | energia | Power Slash | 5 | 1 | 0.93 | 1,736 | 1,621 |
| Duel Master | energia | Power Slash | 5 | 3 | 0.93 | 1,729 | 1,613 |
| Duel Master | energia | Power Slash | 5 | 5 | 0.97 | 1,721 | 1,663 |
| Duel Master | energia | Flame Strike | 3 | 1 | 0.93 | 2,109 | 1,968 |
| Duel Master | energia | Flame Strike | 3 | 3 | 0.95 | 2,157 | 2,049 |
| Duel Master | energia | Gigantic Storm | 6 | 1 | 0.85 | 3,220 | 2,737 |
| Duel Master | energia | Gigantic Storm | 6 | 3 | 0.95 | 3,083 | 2,929 |
| Duel Master | energia | Gigantic Storm | 6 | 5 | 0.98 | 3,281 | 3,227 |
| Duel Master | fuerza | Flame | 6 | 1 | 0.00 | 0 | 0 |
| Duel Master | fuerza | Flame | 6 | 3 | 0.00 | 0 | 0 |
| Duel Master | fuerza | Flame | 6 | 5 | 0.00 | 0 | 0 |
| Duel Master | fuerza | Twister | 6 | 1 | 0.00 | 0 | 0 |
| Duel Master | fuerza | Twister | 6 | 3 | 0.00 | 0 | 0 |
| Duel Master | fuerza | Twister | 6 | 5 | 0.00 | 0 | 0 |
| Duel Master | fuerza | Evil Spirit | 7 | 1 | 0.00 | 0 | 0 |
| Duel Master | fuerza | Evil Spirit | 7 | 3 | 0.00 | 0 | 0 |
| Duel Master | fuerza | Evil Spirit | 7 | 5 | 0.00 | 0 | 0 |
| Duel Master | fuerza | Evil Spirit | 7 | 7 | 0.00 | 0 | 0 |
| Duel Master | fuerza | Hellfire | 4 | 1 | 0.00 | 0 | 0 |
| Duel Master | fuerza | Hellfire | 4 | 3 | 0.00 | 0 | 0 |
| Duel Master | fuerza | Aqua Beam | 6 | 1 | 0.00 | 0 | 0 |
| Duel Master | fuerza | Aqua Beam | 6 | 3 | 0.00 | 0 | 0 |
| Duel Master | fuerza | Aqua Beam | 6 | 5 | 0.00 | 0 | 0 |
| Duel Master | fuerza | Cometfall | 3 | 1 | 0.00 | 0 | 0 |
| Duel Master | fuerza | Cometfall | 3 | 3 | 0.00 | 0 | 0 |
| Duel Master | fuerza | Inferno | 4 | 1 | 0.00 | 0 | 0 |
| Duel Master | fuerza | Inferno | 4 | 3 | 0.00 | 0 | 0 |
| Duel Master | fuerza | Twisting Slash | 2 | 1 | 0.98 | 3,224 | 3,170 |
| Duel Master | fuerza | Fire Slash | 2 | 1 | 0.97 | 3,522 | 3,405 |
| Duel Master | fuerza | Power Slash | 5 | 1 | 0.97 | 3,215 | 3,108 |
| Duel Master | fuerza | Power Slash | 5 | 3 | 0.97 | 3,260 | 3,151 |
| Duel Master | fuerza | Power Slash | 5 | 5 | 0.97 | 3,277 | 3,168 |
| Duel Master | fuerza | Flame Strike | 3 | 1 | 0.98 | 3,612 | 3,552 |
| Duel Master | fuerza | Flame Strike | 3 | 3 | 0.98 | 3,697 | 3,635 |
| Duel Master | fuerza | Gigantic Storm | 6 | 1 | 0.00 | 0 | 0 |
| Duel Master | fuerza | Gigantic Storm | 6 | 3 | 0.00 | 0 | 0 |
| Duel Master | fuerza | Gigantic Storm | 6 | 5 | 0.00 | 0 | 0 |
| Duel Master | hibrida | Flame | 6 | 1 | 0.97 | 1,219 | 1,179 |
| Duel Master | hibrida | Flame | 6 | 3 | 0.35 | 1,425 | 499 |
| Duel Master | hibrida | Flame | 6 | 5 | 0.02 | 914 | 15 |
| Duel Master | hibrida | Twister | 6 | 1 | 1.43 | 1,276 | 1,828 |
| Duel Master | hibrida | Twister | 6 | 3 | 0.68 | 1,266 | 865 |
| Duel Master | hibrida | Twister | 6 | 5 | 0.33 | 1,449 | 483 |
| Duel Master | hibrida | Evil Spirit | 7 | 1 | 1.45 | 1,415 | 2,051 |
| Duel Master | hibrida | Evil Spirit | 7 | 3 | 0.62 | 1,321 | 814 |
| Duel Master | hibrida | Evil Spirit | 7 | 5 | 0.30 | 1,268 | 380 |
| Duel Master | hibrida | Evil Spirit | 7 | 7 | 0.12 | 1,412 | 165 |
| Duel Master | hibrida | Hellfire | 4 | 1 | 0.95 | 1,575 | 1,497 |
| Duel Master | hibrida | Hellfire | 4 | 3 | 0.98 | 1,693 | 1,664 |
| Duel Master | hibrida | Aqua Beam | 6 | 1 | 0.97 | 1,493 | 1,443 |
| Duel Master | hibrida | Aqua Beam | 6 | 3 | 0.95 | 1,499 | 1,424 |
| Duel Master | hibrida | Aqua Beam | 6 | 5 | 0.97 | 1,540 | 1,488 |
| Duel Master | hibrida | Cometfall | 3 | 1 | 0.98 | 1,430 | 1,406 |
| Duel Master | hibrida | Cometfall | 3 | 3 | 0.92 | 1,599 | 1,466 |
| Duel Master | hibrida | Inferno | 4 | 1 | 0.95 | 1,588 | 1,508 |
| Duel Master | hibrida | Inferno | 4 | 3 | 0.98 | 1,519 | 1,494 |
| Duel Master | hibrida | Twisting Slash | 2 | 1 | 0.97 | 2,406 | 2,326 |
| Duel Master | hibrida | Fire Slash | 2 | 1 | 0.95 | 2,779 | 2,640 |
| Duel Master | hibrida | Power Slash | 5 | 1 | 0.93 | 2,459 | 2,295 |
| Duel Master | hibrida | Power Slash | 5 | 3 | 0.93 | 2,488 | 2,322 |
| Duel Master | hibrida | Power Slash | 5 | 5 | 0.95 | 2,447 | 2,325 |
| Duel Master | hibrida | Flame Strike | 3 | 1 | 0.98 | 2,908 | 2,859 |
| Duel Master | hibrida | Flame Strike | 3 | 3 | 0.95 | 2,923 | 2,776 |
| Duel Master | hibrida | Gigantic Storm | 6 | 1 | 0.95 | 1,531 | 1,454 |
| Duel Master | hibrida | Gigantic Storm | 6 | 3 | 0.98 | 1,545 | 1,519 |
| Duel Master | hibrida | Gigantic Storm | 6 | 5 | 0.93 | 1,595 | 1,488 |
| Fist Master | energia | Dragon Roar | 3 | 1 | 3.77 | 2,372 | 8,936 |
| Fist Master | energia | Dragon Roar | 3 | 3 | 3.65 | 2,360 | 8,615 |
| Fist Master | energia | Phoenix Shot | 4 | 1 | 3.82 | 1,076 | 4,106 |
| Fist Master | energia | Phoenix Shot | 4 | 3 | 3.77 | 1,067 | 4,019 |
| Fist Master | fuerza | Dragon Roar | 3 | 1 | 3.83 | 715 | 2,740 |
| Fist Master | fuerza | Dragon Roar | 3 | 3 | 3.73 | 718 | 2,681 |
| Fist Master | fuerza | Phoenix Shot | 4 | 1 | 3.87 | 1,673 | 6,469 |
| Fist Master | fuerza | Phoenix Shot | 4 | 3 | 3.80 | 1,687 | 6,411 |
| Fist Master | vitalidad | Dragon Roar | 3 | 1 | 3.67 | 346 | 1,267 |
| Fist Master | vitalidad | Dragon Roar | 3 | 3 | 3.72 | 343 | 1,276 |
| Fist Master | vitalidad | Phoenix Shot | 4 | 1 | 3.78 | 4,447 | 16,826 |
| Fist Master | vitalidad | Phoenix Shot | 4 | 3 | 3.77 | 4,481 | 16,878 |
| Grand Master | energia | Flame | 6 | 1 | 1.05 | 1,446 | 1,519 |
| Grand Master | energia | Flame | 6 | 3 | 0.28 | 1,444 | 409 |
| Grand Master | energia | Flame | 6 | 5 | 0.05 | 1,228 | 61 |
| Grand Master | energia | Twister | 6 | 1 | 1.23 | 1,401 | 1,728 |
| Grand Master | energia | Twister | 6 | 3 | 0.80 | 1,432 | 1,146 |
| Grand Master | energia | Twister | 6 | 5 | 0.20 | 1,440 | 288 |
| Grand Master | energia | Evil Spirit | 7 | 1 | 1.43 | 1,432 | 2,052 |
| Grand Master | energia | Evil Spirit | 7 | 3 | 0.68 | 1,451 | 992 |
| Grand Master | energia | Evil Spirit | 7 | 5 | 0.27 | 1,328 | 354 |
| Grand Master | energia | Evil Spirit | 7 | 7 | 0.17 | 1,543 | 257 |
| Grand Master | energia | Hellfire | 4 | 1 | 0.88 | 1,644 | 1,453 |
| Grand Master | energia | Hellfire | 4 | 3 | 0.92 | 1,573 | 1,442 |
| Grand Master | energia | Aqua Beam | 6 | 1 | 0.98 | 1,493 | 1,468 |
| Grand Master | energia | Aqua Beam | 6 | 3 | 0.97 | 1,510 | 1,460 |
| Grand Master | energia | Aqua Beam | 6 | 5 | 0.88 | 1,466 | 1,295 |
| Grand Master | energia | Cometfall | 3 | 1 | 0.95 | 1,568 | 1,489 |
| Grand Master | energia | Cometfall | 3 | 3 | 0.95 | 1,523 | 1,446 |
| Grand Master | energia | Inferno | 4 | 1 | 0.95 | 1,577 | 1,498 |
| Grand Master | energia | Inferno | 4 | 3 | 0.93 | 1,632 | 1,523 |
| Grand Master | energia | Decay | 6 | 1 | 1.03 | 5,786,570 | 5,979,456 |
| Grand Master | energia | Decay | 6 | 3 | 1.08 | 5,519,621 | 5,979,589 |
| Grand Master | energia | Decay | 6 | 5 | 1.03 | 5,786,618 | 5,979,505 |
| Grand Master | energia | Ice Storm | 6 | 1 | 0.97 | 1,593 | 1,540 |
| Grand Master | energia | Ice Storm | 6 | 3 | 0.98 | 1,625 | 1,598 |
| Grand Master | energia | Ice Storm | 6 | 5 | 0.98 | 1,579 | 1,553 |
| High Elf | arqueria | Triple Shot | 6 | 1 | 2.93 | 1,462 | 4,289 |
| High Elf | arqueria | Triple Shot | 6 | 3 | 0.98 | 1,426 | 1,402 |
| High Elf | arqueria | Triple Shot | 6 | 5 | 0.98 | 1,465 | 1,441 |
| High Elf | arqueria | Penetration | 6 | 1 | 0.98 | 2,919 | 2,871 |
| High Elf | arqueria | Penetration | 6 | 3 | 0.95 | 3,066 | 2,912 |
| High Elf | arqueria | Penetration | 6 | 5 | 1.00 | 3,188 | 3,188 |
| High Elf | arqueria | Multi-Shot | 6 | 1 | 0.93 | 1,472 | 1,374 |
| High Elf | arqueria | Multi-Shot | 6 | 3 | 1.00 | 1,488 | 1,488 |
| High Elf | arqueria | Multi-Shot | 6 | 5 | 0.97 | 1,522 | 1,472 |
| High Elf | melee | Triple Shot | 6 | 1 | 2.92 | 1,559 | 4,547 |
| High Elf | melee | Triple Shot | 6 | 3 | 0.97 | 1,506 | 1,456 |
| High Elf | melee | Triple Shot | 6 | 5 | 0.97 | 1,597 | 1,544 |
| High Elf | melee | Penetration | 6 | 1 | 1.00 | 3,366 | 3,366 |
| High Elf | melee | Penetration | 6 | 3 | 1.00 | 3,498 | 3,498 |
| High Elf | melee | Penetration | 6 | 5 | 0.97 | 3,416 | 3,302 |
| High Elf | melee | Multi-Shot | 6 | 1 | 0.98 | 1,578 | 1,551 |
| High Elf | melee | Multi-Shot | 6 | 3 | 0.98 | 1,628 | 1,601 |
| High Elf | melee | Multi-Shot | 6 | 5 | 0.98 | 1,649 | 1,622 |
| Lord Emperor | comando | Earthshake | 10 | 1 | 0.97 | 4,037 | 3,903 |
| Lord Emperor | comando | Earthshake | 10 | 3 | 1.00 | 4,037 | 4,037 |
| Lord Emperor | comando | Earthshake | 10 | 5 | 0.97 | 4,075 | 3,939 |
| Lord Emperor | comando | Earthshake | 10 | 7 | 0.95 | 4,059 | 3,856 |
| Lord Emperor | comando | Electric Spike | 10 | 1 | 0.00 | 0 | 0 |
| Lord Emperor | comando | Electric Spike | 10 | 3 | 0.00 | 0 | 0 |
| Lord Emperor | comando | Electric Spike | 10 | 5 | 0.00 | 0 | 0 |
| Lord Emperor | comando | Electric Spike | 10 | 7 | 0.00 | 0 | 0 |
| Lord Emperor | comando | Fire Scream | 6 | 1 | 0.00 | 0 | 0 |
| Lord Emperor | comando | Fire Scream | 6 | 3 | 0.00 | 0 | 0 |
| Lord Emperor | comando | Fire Scream | 6 | 5 | 0.00 | 0 | 0 |
| Lord Emperor | comando | Chaotic Diseier | 6 | 1 | 0.00 | 0 | 0 |
| Lord Emperor | comando | Chaotic Diseier | 6 | 3 | 0.00 | 0 | 0 |
| Lord Emperor | comando | Chaotic Diseier | 6 | 5 | 0.00 | 0 | 0 |
| Lord Emperor | fuerza | Earthshake | 10 | 1 | 1.00 | 4,393 | 4,393 |
| Lord Emperor | fuerza | Earthshake | 10 | 3 | 0.98 | 4,346 | 4,274 |
| Lord Emperor | fuerza | Earthshake | 10 | 5 | 0.88 | 4,398 | 3,885 |
| Lord Emperor | fuerza | Earthshake | 10 | 7 | 0.95 | 4,392 | 4,172 |
| Lord Emperor | fuerza | Electric Spike | 10 | 1 | 0.00 | 0 | 0 |
| Lord Emperor | fuerza | Electric Spike | 10 | 3 | 0.00 | 0 | 0 |
| Lord Emperor | fuerza | Electric Spike | 10 | 5 | 0.00 | 0 | 0 |
| Lord Emperor | fuerza | Electric Spike | 10 | 7 | 0.00 | 0 | 0 |
| Lord Emperor | fuerza | Fire Scream | 6 | 1 | 0.00 | 0 | 0 |
| Lord Emperor | fuerza | Fire Scream | 6 | 3 | 0.00 | 0 | 0 |
| Lord Emperor | fuerza | Fire Scream | 6 | 5 | 0.00 | 0 | 0 |
| Lord Emperor | fuerza | Chaotic Diseier | 6 | 1 | 0.00 | 0 | 0 |
| Lord Emperor | fuerza | Chaotic Diseier | 6 | 3 | 0.00 | 0 | 0 |
| Lord Emperor | fuerza | Chaotic Diseier | 6 | 5 | 0.00 | 0 | 0 |

## Skills cuyo rendimiento cambia con la distancia

| Clase | Arquetipo | Skill | Daño/uso cerca | Daño/uso lejos | Caída |
|---|---|---|---|---|---|
| Blade Master | fuerza | Rageful Blow | 3,512 (dist 1) | 3,318 (dist 3) | 6 % |
| Blade Master | energia | Rageful Blow | 4,343 (dist 1) | 4,616 (dist 3) | -6 % |
| Blade Master | energia | Strike of Destruction | 4,938 (dist 1) | 4,680 (dist 5) | 5 % |
| Grand Master | energia | Flame | 1,519 (dist 1) | 61 (dist 5) | 96 % |
| Grand Master | energia | Twister | 1,728 (dist 1) | 288 (dist 5) | 83 % |
| Grand Master | energia | Evil Spirit | 2,052 (dist 1) | 257 (dist 7) | 87 % |
| Grand Master | energia | Aqua Beam | 1,468 (dist 1) | 1,295 (dist 5) | 12 % |
| High Elf | arqueria | Triple Shot | 4,289 (dist 1) | 1,441 (dist 5) | 66 % |
| High Elf | arqueria | Penetration | 2,871 (dist 1) | 3,188 (dist 5) | -11 % |
| High Elf | arqueria | Multi-Shot | 1,374 (dist 1) | 1,472 (dist 5) | -7 % |
| High Elf | melee | Triple Shot | 4,547 (dist 1) | 1,544 (dist 5) | 66 % |
| Duel Master | energia | Flame | 2,405 (dist 1) | 33 (dist 5) | 99 % |
| Duel Master | energia | Twister | 3,718 (dist 1) | 750 (dist 5) | 80 % |
| Duel Master | energia | Evil Spirit | 3,617 (dist 1) | 197 (dist 7) | 95 % |
| Duel Master | energia | Hellfire | 2,653 (dist 1) | 3,161 (dist 3) | -19 % |
| Duel Master | energia | Cometfall | 2,623 (dist 1) | 3,019 (dist 3) | -15 % |
| Duel Master | energia | Gigantic Storm | 2,737 (dist 1) | 3,227 (dist 5) | -18 % |
| Duel Master | hibrida | Flame | 1,179 (dist 1) | 15 (dist 5) | 99 % |
| Duel Master | hibrida | Twister | 1,828 (dist 1) | 483 (dist 5) | 74 % |
| Duel Master | hibrida | Evil Spirit | 2,051 (dist 1) | 165 (dist 7) | 92 % |
| Duel Master | hibrida | Hellfire | 1,497 (dist 1) | 1,664 (dist 3) | -11 % |
| Lord Emperor | fuerza | Earthshake | 4,393 (dist 1) | 4,172 (dist 7) | 5 % |
| Dimension Master | energia | Drain Life | 1,461 (dist 1) | 1,315 (dist 5) | 10 % |
| Dimension Master | energia | Explosion | 902 (dist 1) | 846 (dist 5) | 6 % |
