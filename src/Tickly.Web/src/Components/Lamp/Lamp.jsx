import { lampMarkup } from '../../markup';

function Lamp() {
  return <div dangerouslySetInnerHTML={{ __html: lampMarkup }} />;
}

export default Lamp;
