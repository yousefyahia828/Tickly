import { useRef } from 'react';
import Controls from '../../Components/Controls/Controls';
import Lamp from '../../Components/Lamp/Lamp';
import AuthCard from '../../Components/AuthCard/AuthCard';
import useLampScene from '../../hooks/useLampScene';

function Home() {
  const lampApi = useRef(null);
  useLampScene(lampApi);

  return (
    <>
      <div className="ambient-glow" />
      <canvas id="dustCanvas" />
      <Controls />
      <main className="scene-container">
        <Lamp />
        <AuthCard lampApi={lampApi} />
      </main>
    </>
  );
}

export default Home;
