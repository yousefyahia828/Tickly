import { controlsMarkup } from '../../markup';

function Controls() {
  return <div dangerouslySetInnerHTML={{ __html: controlsMarkup }} />;
}

export default Controls;
