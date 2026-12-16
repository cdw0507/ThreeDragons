# 지형 지도 재생성

Natural Earth [음영 기복도](https://www.naturalearthdata.com/downloads/10m-raster-data/10m-shaded-relief/)와 [물리 지형](https://www.naturalearthdata.com/downloads/10m-physical-vectors/)의 [공개 자료](https://www.naturalearthdata.com/about/terms-of-use/)를 사용한다. Google Earth 이미지는 포함하지 않는다.

1. 별도 작업 폴더에 SR_HR 2.0.0, ne_10m_land 5.1.1, ne_10m_lakes 5.0.0, ne_10m_rivers_lake_centerlines 5.0.0을 압축 해제한다.
2. 같은 폴더에 earth.cjs를 복사하고 npm install sharp@0.35.6 shapefile@0.6.6 후 node earth.cjs를 실행한다.
3. ChinaRelief.jpg와 ChinaCoast.bytes를 Assets/Resources에 복사한다. 기존 meta를 유지한다. 배경은 북쪽이 위인 3120×1740 래스터이며 해안 마스크는 768×504이다. MapView.ComputeBounds의 범위를 변경하면 두 자료를 함께 갱신한다.

4. 같은 자료로 `node earth.cjs --horizon`을 실행하고 HorizonRelief.jpg를 Assets/Resources에 복사한다. 이 배경은 동경 50~170도, 남위 20~북위 70도이며 구면의 먼 지형에 사용한다.
